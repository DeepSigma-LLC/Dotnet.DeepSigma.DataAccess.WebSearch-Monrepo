using System.Net;
using DeepSigma.DataAccess.Web;
using DeepSigma.DataAccess.Web.Throttling;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Brave.Internal;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace DeepSigma.DataAccess.WebSearch.Brave;

/// <summary>
/// Typed client for the Brave Search API. Each API group is a property: <see cref="Web"/>, <see cref="News"/>,
/// <see cref="Videos"/>, <see cref="Images"/>, <see cref="Suggest"/> and <see cref="Spellcheck"/>.
/// </summary>
/// <remarks>
/// <para>
/// Use <see cref="BraveSearchProvider"/> instead when you want Brave behind the provider-neutral
/// <see cref="IWebSearchProvider"/> interface, so it can be swapped with other providers.
/// </para>
/// <para>
/// Failures are reported with the shared <see cref="WebSearchException"/> family. Brave's <c>error.code</c> decides
/// first, then the HTTP status:
/// <list type="table">
///   <listheader><term>Condition</term><description>Exception</description></listheader>
///   <item><term><c>SUBSCRIPTION_TOKEN_INVALID</c> (HTTP 422), <c>SUBSCRIPTION_NOT_FOUND</c>, <c>RESOURCE_NOT_ALLOWED</c>, HTTP 401/403</term><description><see cref="AuthenticationFailedException"/></description></item>
///   <item><term><c>RATE_LIMITED</c> (HTTP 429)</term><description><see cref="RateLimitedException"/>, with <see cref="RateLimitedException.RetryAfter"/> from <c>X-RateLimit-Reset</c></description></item>
///   <item><term><c>QUOTA_LIMITED</c> (HTTP 429), <c>USAGE_LIMIT_EXCEEDED</c>, <c>CREDIT_EXHAUSTED</c>, HTTP 402</term><description><see cref="QuotaExceededException"/></description></item>
///   <item><term><c>OPTION_NOT_IN_PLAN</c>, <c>API_VERSION_NOT_FOUND</c>, HTTP 404</term><description><see cref="ProviderConfigurationException"/></description></item>
///   <item><term>Other HTTP 400/422 and 4xx</term><description><see cref="InvalidSearchRequestException"/></description></item>
///   <item><term>Network failure or timeout, HTTP 5xx, <c>INTERNAL</c></term><description><see cref="ProviderUnavailableException"/></description></item>
///   <item><term>Malformed or empty JSON</term><description><see cref="ProviderResponseException"/></description></item>
/// </list>
/// </para>
/// <para>
/// Search results are provided by Brave Search; follow Brave's terms of use for display and storage of results.
/// </para>
/// </remarks>
public sealed class BraveSearchAPI
{
    /// <summary>The provider name used on hits, on errors and as the DI service key: <c>brave</c>.</summary>
    public const string ProviderName = "brave";

    /// <summary>
    /// Creates a standalone client (no dependency injection needed). Requests are spaced by
    /// <see cref="BraveOptions.RequestsPerSecond"/>, and HTTP 429/503 responses are retried with backoff.
    /// </summary>
    /// <param name="apiKey">The Brave Search API key. Cannot be null or whitespace.</param>
    /// <param name="options">Other settings, or <see langword="null"/> for the defaults. Its <see cref="BraveOptions.ApiKey"/> is ignored.</param>
    /// <param name="logger">Optional logger for timings and failures.</param>
    /// <exception cref="ArgumentException"><paramref name="apiKey"/> is null or whitespace.</exception>
    public BraveSearchAPI(string apiKey, BraveOptions? options = null, ILogger<BraveSearchAPI>? logger = null)
        : this(WithKey(apiKey, options), logger)
    {
    }

    /// <summary>Creates a standalone client from settings that include <see cref="BraveOptions.ApiKey"/>.</summary>
    /// <param name="options">The settings. <see cref="BraveOptions.ApiKey"/> is required.</param>
    /// <param name="logger">Optional logger for timings and failures.</param>
    /// <exception cref="ArgumentException"><see cref="BraveOptions.ApiKey"/> is not set.</exception>
    public BraveSearchAPI(BraveOptions options, ILogger<BraveSearchAPI>? logger = null)
        : this(CreateHttpClient(options), options, logger)
    {
    }

    /// <summary>
    /// Creates a client over an existing <see cref="HttpClient"/>, e.g. one from <see cref="IHttpClientFactory"/>.
    /// This is the constructor used by
    /// <see cref="ServiceCollectionExtensions.AddBraveSearch(Microsoft.Extensions.DependencyInjection.IServiceCollection, Action{BraveOptions})"/>.
    /// </summary>
    /// <param name="httpClient">The HTTP client to send requests with. Its <c>BaseAddress</c> is not used.</param>
    /// <param name="options">The settings. <see cref="BraveOptions.ApiKey"/> is required.</param>
    /// <param name="logger">Optional logger for timings and failures.</param>
    /// <exception cref="ArgumentException"><see cref="BraveOptions.ApiKey"/> is not set.</exception>
    public BraveSearchAPI(HttpClient httpClient, BraveOptions options, ILogger<BraveSearchAPI>? logger = null)
        : this(new HttpApi(httpClient, jsonOptions: BraveJson.Options), options, logger)
    {
    }

    internal BraveSearchAPI(IHttpApi http, BraveOptions options, ILogger? logger)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(options);
        if (string.IsNullOrWhiteSpace(options.ApiKey))
            throw new ArgumentException("BraveOptions.ApiKey must be set to your Brave Search API key.", nameof(options));

        Options = options;
        var utilities = new BraveApiUtilities(http, options, logger ?? NullLogger.Instance);
        Web = new WebData(utilities, options);
        News = new NewsData(utilities, options);
        Videos = new VideosData(utilities, options);
        Images = new ImagesData(utilities, options);
        Suggest = new SuggestData(utilities, options);
        Spellcheck = new SpellcheckData(utilities, options);
    }

    /// <summary>The settings this client uses.</summary>
    public BraveOptions Options { get; }

    /// <summary>Web search.</summary>
    public WebData Web { get; }

    /// <summary>News search.</summary>
    public NewsData News { get; }

    /// <summary>Video search.</summary>
    public VideosData Videos { get; }

    /// <summary>Image search.</summary>
    public ImagesData Images { get; }

    /// <summary>Autosuggest (query completion). Needs an Autosuggest plan.</summary>
    public SuggestData Suggest { get; }

    /// <summary>Spellcheck. Needs a Spellcheck plan.</summary>
    public SpellcheckData Spellcheck { get; }

    private static BraveOptions WithKey(string apiKey, BraveOptions? options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
        var copy = new BraveOptions();
        options?.CopyTo(copy);
        copy.ApiKey = apiKey;
        return copy;
    }

    private static HttpClient CreateHttpClient(BraveOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return HttpPipeline.CreateClient(
            new SocketsHttpHandler
            {
                PooledConnectionLifetime = TimeSpan.FromMinutes(2),
                AutomaticDecompression = DecompressionMethods.All,
            },
            new HttpPipelineOptions
            {
                Retry = new RetryAfterOptions { MaxAttempts = 3 },
                Throttle = new MinIntervalOptions { MinInterval = options.MinInterval, Key = ProviderName },
            });
    }
}
