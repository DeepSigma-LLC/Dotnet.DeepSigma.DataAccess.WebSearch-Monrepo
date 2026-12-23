using System.Diagnostics;
using System.Net;
using System.Text.Json;
using DeepSigma.DataAccess.Web;
using DeepSigma.DataAccess.Web.Throttling;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Searxng.Internal;
using DeepSigma.DataAccess.WebSearch.Searxng.Internal.Dto;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace DeepSigma.DataAccess.WebSearch.Searxng;

/// <summary>
/// Typed client for a SearXNG instance's JSON search API. Returns the full SearXNG response
/// (results, answers, corrections, suggestions and unresponsive-engine warnings).
/// </summary>
/// <remarks>
/// <para>
/// Use <see cref="SearxngSearchProvider"/> instead when you want SearXNG behind the provider-neutral
/// <see cref="IWebSearchProvider"/> interface, so it can be swapped with other providers.
/// </para>
/// <para>
/// Failures are reported with the shared <see cref="WebSearchException"/> family:
/// <list type="table">
///   <listheader><term>Condition</term><description>Exception</description></listheader>
///   <item><term>Network failure or timeout, HTTP 5xx</term><description><see cref="ProviderUnavailableException"/></description></item>
///   <item><term>HTTP 403 (JSON output disabled), HTTP 404 (wrong path)</term><description><see cref="ProviderConfigurationException"/></description></item>
///   <item><term>HTTP 401</term><description><see cref="AuthenticationFailedException"/></description></item>
///   <item><term>HTTP 429</term><description><see cref="RateLimitedException"/></description></item>
///   <item><term>Other HTTP 4xx</term><description><see cref="InvalidSearchRequestException"/></description></item>
///   <item><term>Malformed or empty JSON</term><description><see cref="ProviderResponseException"/></description></item>
/// </list>
/// </para>
/// </remarks>
public sealed class SearxngClient
{
    /// <summary>The provider name used on hits and as the DI service key: <c>searxng</c>.</summary>
    public const string ProviderName = "searxng";

    private static readonly JsonSerializerOptions JsonOptions =
        new(Serializer.DefaultJsonOptions) { TypeInfoResolver = JsonContext.Default };

    private readonly IHttpApi _http;
    private readonly SearxngOptions _options;
    private readonly ILogger _logger;

    /// <summary>
    /// Creates a standalone client (no dependency injection needed). The client retries HTTP 429/503 responses,
    /// honoring <c>Retry-After</c>.
    /// </summary>
    /// <param name="options">The instance settings. <see cref="SearxngOptions.BaseUri"/> is required.</param>
    /// <param name="logger">Optional logger for timings and failures.</param>
    /// <exception cref="ArgumentException"><see cref="SearxngOptions.BaseUri"/> is not set.</exception>
    public SearxngClient(SearxngOptions options, ILogger<SearxngClient>? logger = null)
        : this(CreateHttpClient(), options, logger)
    {
    }

    /// <summary>
    /// Creates a client over an existing <see cref="HttpClient"/>, e.g. one from <see cref="IHttpClientFactory"/>.
    /// This is the constructor used by
    /// <see cref="ServiceCollectionExtensions.AddSearxng(Microsoft.Extensions.DependencyInjection.IServiceCollection, Action{SearxngOptions})"/>.
    /// </summary>
    /// <param name="httpClient">The HTTP client to send requests with. Its <c>BaseAddress</c> is not used.</param>
    /// <param name="options">The instance settings. <see cref="SearxngOptions.BaseUri"/> is required.</param>
    /// <param name="logger">Optional logger for timings and failures.</param>
    /// <exception cref="ArgumentException"><see cref="SearxngOptions.BaseUri"/> is not set.</exception>
    public SearxngClient(HttpClient httpClient, SearxngOptions options, ILogger<SearxngClient>? logger = null)
        : this(new HttpApi(httpClient, jsonOptions: JsonOptions), options, logger)
    {
    }

    internal SearxngClient(IHttpApi http, SearxngOptions options, ILogger? logger)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(options);
        if (options.BaseUri is null)
            throw new ArgumentException("SearxngOptions.BaseUri must be set, e.g. http://localhost:8080.", nameof(options));

        _http = http;
        _options = options;
        _logger = logger ?? NullLogger.Instance;
    }

    /// <summary>The SearXNG instance this client talks to.</summary>
    public Uri BaseUri => _options.BaseUri!;

    /// <summary>Searches the SearXNG instance.</summary>
    /// <param name="query">The search terms. Cannot be null or whitespace.</param>
    /// <param name="options">
    /// Search options, or <see langword="null"/> for the instance defaults. Pass a <see cref="SearxngSearchOptions"/>
    /// to choose engines or categories.
    /// </param>
    /// <param name="cancellationToken">Cancels the search.</param>
    /// <returns>The full SearXNG response. <see cref="SearxngResponse.Results"/> may be empty.</returns>
    /// <exception cref="ArgumentException"><paramref name="query"/> is null or whitespace.</exception>
    /// <exception cref="WebSearchException">The search failed; see the class remarks for which subtype means what.</exception>
    public async Task<SearxngResponse> SearchAsync(string query, WebSearchOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);

        var url = new Uri(BaseUri, $"{_options.SearchPath}?{SearxngQueryBuilder.Build(query, options)}");
        var stopwatch = Stopwatch.StartNew();

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Accept.ParseAdd("application/json");
        if (!string.IsNullOrWhiteSpace(_options.UserAgent))
            request.Headers.UserAgent.TryParseAdd(_options.UserAgent);

        HttpApiResponse response;
        try
        {
            response = await _http.SendForResponseAsync(request, TimeoutSeconds, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is OperationCanceledException or TimeoutException && !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "SearXNG request timed out after {Timeout}", _options.Timeout);
            throw new ProviderUnavailableException(ProviderName, $"SearXNG at {BaseUri} did not answer within {_options.Timeout.TotalSeconds:0.#}s.", ex);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "SearXNG at {BaseUri} is unreachable", BaseUri);
            throw new ProviderUnavailableException(ProviderName, $"Could not reach SearXNG at {BaseUri}: {ex.Message}", ex);
        }

        if (!response.IsSuccess)
            throw MapFailure(response);

        SearxngJsonResponse? dto;
        try
        {
            dto = Serializer.LoadFromJson<SearxngJsonResponse>(response.Body, JsonOptions);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse the SearXNG response for query {Query}", query);
            throw new ProviderResponseException(ProviderName, "SearXNG returned a response that is not valid search JSON.", ex);
        }

        if (dto is null)
            throw new ProviderResponseException(ProviderName, "SearXNG returned an empty response.");

        var result = SearxngResponseMapper.Map(dto, query, options, BaseUri, stopwatch.Elapsed);
        _logger.LogDebug("SearXNG search completed in {ElapsedMs} ms with {Count} results",
            stopwatch.ElapsedMilliseconds, result.Results.Count);
        return result;
    }

    private int TimeoutSeconds => (int)Math.Ceiling(_options.Timeout.TotalSeconds);

    private WebSearchException MapFailure(HttpApiResponse response)
    {
        var code = (int)response.StatusCode;
        var detail = string.IsNullOrWhiteSpace(response.Body) ? "" : $" {Truncate(response.Body, 200)}";
        _logger.LogWarning("SearXNG returned HTTP {StatusCode}", code);

        return response.StatusCode switch
        {
            HttpStatusCode.Forbidden => new ProviderConfigurationException(ProviderName,
                "SearXNG refused the JSON request (HTTP 403). JSON output is probably disabled: add 'json' to " +
                "search.formats in the instance's settings.yml."),
            HttpStatusCode.NotFound => new ProviderConfigurationException(ProviderName,
                $"SearXNG returned HTTP 404 for '{_options.SearchPath}'. Check SearxngOptions.BaseUri and SearchPath."),
            HttpStatusCode.Unauthorized => new AuthenticationFailedException(ProviderName,
                "SearXNG requires authentication (HTTP 401). The instance is probably behind an authenticating proxy."),
            HttpStatusCode.TooManyRequests => new RateLimitedException(ProviderName,
                "SearXNG's rate limiter rejected the request (HTTP 429).", response.RetryAfter),
            _ when code >= 500 => new ProviderUnavailableException(ProviderName,
                $"SearXNG failed with HTTP {code}.{detail}"),
            _ => new InvalidSearchRequestException(ProviderName,
                $"SearXNG rejected the request with HTTP {code}.{detail}"),
        };
    }

    private static string Truncate(string text, int max) => text.Length <= max ? text : text[..max] + "…";

    private static HttpClient CreateHttpClient() =>
        HttpPipeline.CreateClient(
            new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(2) },
            new HttpPipelineOptions { Retry = new RetryAfterOptions { MaxAttempts = 3 } });
}
