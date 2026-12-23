using DeepSigma.DataAccess.Web;
using DeepSigma.DataAccess.Web.Throttling;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.SerpApi.Internal;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace DeepSigma.DataAccess.WebSearch.SerpApi;

/// <summary>
/// Typed client for SerpApi (<c>https://serpapi.com</c>), grouped by API: <see cref="Search"/>,
/// <see cref="Account"/> and <see cref="Locations"/>.
/// </summary>
/// <remarks>
/// <para>
/// Use <see cref="SerpApiSearchProvider"/> instead when you want SerpApi behind the provider-neutral
/// <see cref="IWebSearchProvider"/> interface, so it can be swapped with other providers.
/// </para>
/// <para>
/// Every failure is reported with the shared <see cref="WebSearchException"/> family (see
/// <see cref="SerpApiResponseGuard"/> for how SerpApi's errors map): network failures and timeouts throw
/// <see cref="ProviderUnavailableException"/>, malformed JSON throws <see cref="ProviderResponseException"/>.
/// </para>
/// </remarks>
public sealed class SerpApiAPI
{
    /// <summary>The provider name used on hits, in exceptions and as the DI service key: <c>serpapi</c>.</summary>
    public const string ProviderName = "serpapi";

    /// <summary>
    /// Creates a standalone client (no dependency injection needed). The client retries HTTP 429/503 responses,
    /// honoring <c>Retry-After</c>.
    /// </summary>
    /// <param name="apiKey">Your SerpApi key. Overrides <see cref="SerpApiOptions.ApiKey"/>.</param>
    /// <param name="options">Other settings, or <see langword="null"/> for the defaults. Not modified.</param>
    /// <param name="logger">Optional logger for failures.</param>
    /// <exception cref="ArgumentException"><paramref name="apiKey"/> is null or whitespace.</exception>
    public SerpApiAPI(string apiKey, SerpApiOptions? options = null, ILogger<SerpApiAPI>? logger = null)
        : this(CreateHttpClient(), WithKey(apiKey, options), logger)
    {
    }

    /// <summary>
    /// Creates a client over an existing <see cref="HttpClient"/>, e.g. one from <see cref="IHttpClientFactory"/>.
    /// This is the constructor used by
    /// <see cref="ServiceCollectionExtensions.AddSerpApi(Microsoft.Extensions.DependencyInjection.IServiceCollection, Action{SerpApiOptions})"/>.
    /// </summary>
    /// <param name="httpClient">The HTTP client to send requests with. Its <c>BaseAddress</c> is not used.</param>
    /// <param name="options">The settings. <see cref="SerpApiOptions.ApiKey"/> is required.</param>
    /// <param name="logger">Optional logger for failures.</param>
    /// <exception cref="ArgumentException"><see cref="SerpApiOptions.ApiKey"/> is not set.</exception>
    public SerpApiAPI(HttpClient httpClient, SerpApiOptions options, ILogger<SerpApiAPI>? logger = null)
        : this(new HttpApi(httpClient, jsonOptions: SerpApiJsonContext.JsonOptions), options, logger)
    {
    }

    internal SerpApiAPI(IHttpApi http, SerpApiOptions options, ILogger? logger)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(options);
        if (string.IsNullOrWhiteSpace(options.ApiKey))
            throw new ArgumentException("SerpApiOptions.ApiKey must be set. Get a key at https://serpapi.com/manage-api-key.", nameof(options));

        var utilities = new SerpApiUtilities(http, options, logger ?? NullLogger.Instance);
        Search = new SearchData(utilities);
        Account = new AccountData(utilities);
        Locations = new LocationsData(utilities);
    }

    /// <summary>The Search API: Google and every other SerpApi engine. Costs one credit per uncached search.</summary>
    public SearchData Search { get; }

    /// <summary>The Account API: plan and usage. Free.</summary>
    public AccountData Account { get; }

    /// <summary>The Locations API: values for <see cref="SerpApiSearchOptions.Location"/>. Free.</summary>
    public LocationsData Locations { get; }

    private static SerpApiOptions WithKey(string apiKey, SerpApiOptions? options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
        var copy = new SerpApiOptions();
        options?.CopyTo(copy);
        copy.ApiKey = apiKey;
        return copy;
    }

    private static HttpClient CreateHttpClient() =>
        HttpPipeline.CreateClient(
            new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(2) },
            new HttpPipelineOptions { Retry = new RetryAfterOptions { MaxAttempts = 3 } });
}
