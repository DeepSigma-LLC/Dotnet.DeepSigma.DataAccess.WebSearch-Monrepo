using DeepSigma.DataAccess.Web;
using DeepSigma.DataAccess.Web.Throttling;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Tavily.Internal;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace DeepSigma.DataAccess.WebSearch.Tavily;

/// <summary>
/// Typed client for the Tavily API (<c>https://tavily.com</c>), grouped by endpoint: <see cref="Search"/>,
/// <see cref="Extract"/>, <see cref="Crawl"/>, <see cref="Map"/> and <see cref="Usage"/>.
/// </summary>
/// <remarks>
/// <para>
/// Use <see cref="TavilySearchProvider"/> instead when you want Tavily behind the provider-neutral
/// <see cref="IWebSearchProvider"/> interface, so it can be swapped with other providers.
/// </para>
/// <para>
/// Every failure is reported with the shared <see cref="WebSearchException"/> family (see
/// <see cref="TavilyResponseGuard"/> for how Tavily's errors map): network failures and timeouts throw
/// <see cref="ProviderUnavailableException"/>, malformed JSON throws <see cref="ProviderResponseException"/>.
/// </para>
/// </remarks>
public sealed class TavilyAPI
{
    /// <summary>The provider name used on hits, in exceptions and as the DI service key: <c>tavily</c>.</summary>
    public const string ProviderName = "tavily";

    /// <summary>
    /// Creates a standalone client (no dependency injection needed). The client retries HTTP 429/503 responses,
    /// honoring <c>Retry-After</c>.
    /// </summary>
    /// <param name="apiKey">Your Tavily key (<c>tvly-...</c>). Overrides <see cref="TavilyOptions.ApiKey"/>.</param>
    /// <param name="options">Other settings, or <see langword="null"/> for the defaults. Not modified.</param>
    /// <param name="logger">Optional logger for failures.</param>
    /// <exception cref="ArgumentException"><paramref name="apiKey"/> is null or whitespace.</exception>
    public TavilyAPI(string apiKey, TavilyOptions? options = null, ILogger<TavilyAPI>? logger = null)
        : this(CreateHttpClient(), WithKey(apiKey, options), logger)
    {
    }

    /// <summary>
    /// Creates a client over an existing <see cref="HttpClient"/>, e.g. one from <see cref="IHttpClientFactory"/>.
    /// This is the constructor used by
    /// <see cref="ServiceCollectionExtensions.AddTavily(Microsoft.Extensions.DependencyInjection.IServiceCollection, Action{TavilyOptions})"/>.
    /// </summary>
    /// <param name="httpClient">The HTTP client to send requests with. Its <c>BaseAddress</c> is not used.</param>
    /// <param name="options">The settings. <see cref="TavilyOptions.ApiKey"/> is required.</param>
    /// <param name="logger">Optional logger for failures.</param>
    /// <exception cref="ArgumentException"><see cref="TavilyOptions.ApiKey"/> is not set.</exception>
    public TavilyAPI(HttpClient httpClient, TavilyOptions options, ILogger<TavilyAPI>? logger = null)
        : this(new HttpApi(httpClient, jsonOptions: TavilyJsonContext.JsonOptions), options, logger)
    {
    }

    internal TavilyAPI(IHttpApi http, TavilyOptions options, ILogger? logger)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(options);
        if (string.IsNullOrWhiteSpace(options.ApiKey))
            throw new ArgumentException("TavilyOptions.ApiKey must be set. Get a key at https://app.tavily.com.", nameof(options));

        var utilities = new TavilyUtilities(http, options, logger ?? NullLogger.Instance);
        Search = new SearchData(utilities);
        Extract = new ExtractData(utilities);
        Crawl = new CrawlData(utilities);
        Map = new MapData(utilities);
        Usage = new UsageData(utilities);
    }

    /// <summary>The Search API. 1 credit per basic search, 2 per advanced search.</summary>
    public SearchData Search { get; }

    /// <summary>The Extract API: page content for up to 20 URLs. 1 credit per 5 successful URLs (2 at advanced depth).</summary>
    public ExtractData Extract { get; }

    /// <summary>The Crawl API: traverse a site and extract its pages. Map cost plus Extract cost.</summary>
    public CrawlData Crawl { get; }

    /// <summary>The Map API: discover a site's URLs. 1 credit per 10 pages (2 with instructions).</summary>
    public MapData Map { get; }

    /// <summary>The Usage API: credits used this billing cycle. Free.</summary>
    public UsageData Usage { get; }

    private static TavilyOptions WithKey(string apiKey, TavilyOptions? options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
        var copy = new TavilyOptions();
        options?.CopyTo(copy);
        copy.ApiKey = apiKey;
        return copy;
    }

    private static HttpClient CreateHttpClient() =>
        HttpPipeline.CreateClient(
            new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(2) },
            new HttpPipelineOptions { Retry = new RetryAfterOptions { MaxAttempts = 3 } });
}
