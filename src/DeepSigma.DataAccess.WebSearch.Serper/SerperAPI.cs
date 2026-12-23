using DeepSigma.DataAccess.Web;
using DeepSigma.DataAccess.Web.Throttling;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Serper.Internal;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace DeepSigma.DataAccess.WebSearch.Serper;

/// <summary>
/// Typed client for Serper (<c>https://serper.dev</c>), the Google SERP API, grouped by endpoint:
/// <see cref="Search"/>, <see cref="News"/>, <see cref="Images"/>, <see cref="Videos"/>, <see cref="Places"/>,
/// <see cref="Shopping"/>, <see cref="Scholar"/> and <see cref="Autocomplete"/>.
/// </summary>
/// <remarks>
/// <para>
/// Serper is not SerpApi (<c>serpapi.com</c>); that service has its own package,
/// <c>DeepSigma.DataAccess.WebSearch.SerpApi</c>.
/// </para>
/// <para>
/// Use <see cref="SerperSearchProvider"/> instead when you want Serper behind the provider-neutral
/// <see cref="IWebSearchProvider"/> interface, so it can be swapped with other providers.
/// </para>
/// <para>
/// Every failure is reported with the shared <see cref="WebSearchException"/> family (see
/// <see cref="SerperResponseGuard"/> for how Serper's errors map): network failures and timeouts throw
/// <see cref="ProviderUnavailableException"/>, malformed JSON throws <see cref="ProviderResponseException"/>.
/// </para>
/// </remarks>
public sealed class SerperAPI
{
    /// <summary>The provider name used on hits, in exceptions and as the DI service key: <c>serper</c>.</summary>
    public const string ProviderName = "serper";

    /// <summary>
    /// Creates a standalone client (no dependency injection needed). The client retries HTTP 429/503 responses,
    /// honoring <c>Retry-After</c>.
    /// </summary>
    /// <param name="apiKey">Your Serper key. Overrides <see cref="SerperOptions.ApiKey"/>.</param>
    /// <param name="options">Other settings, or <see langword="null"/> for the defaults. Not modified.</param>
    /// <param name="logger">Optional logger for failures.</param>
    /// <exception cref="ArgumentException"><paramref name="apiKey"/> is null or whitespace.</exception>
    public SerperAPI(string apiKey, SerperOptions? options = null, ILogger<SerperAPI>? logger = null)
        : this(CreateHttpClient(), WithKey(apiKey, options), logger)
    {
    }

    /// <summary>
    /// Creates a client over an existing <see cref="HttpClient"/>, e.g. one from <see cref="IHttpClientFactory"/>.
    /// This is the constructor used by
    /// <see cref="ServiceCollectionExtensions.AddSerper(Microsoft.Extensions.DependencyInjection.IServiceCollection, Action{SerperOptions})"/>.
    /// </summary>
    /// <param name="httpClient">The HTTP client to send requests with. Its <c>BaseAddress</c> is not used.</param>
    /// <param name="options">The settings. <see cref="SerperOptions.ApiKey"/> is required.</param>
    /// <param name="logger">Optional logger for failures.</param>
    /// <exception cref="ArgumentException"><see cref="SerperOptions.ApiKey"/> is not set.</exception>
    public SerperAPI(HttpClient httpClient, SerperOptions options, ILogger<SerperAPI>? logger = null)
        : this(new HttpApi(httpClient, jsonOptions: SerperJsonContext.JsonOptions), options, logger)
    {
    }

    internal SerperAPI(IHttpApi http, SerperOptions options, ILogger? logger)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(options);
        if (string.IsNullOrWhiteSpace(options.ApiKey))
            throw new ArgumentException("SerperOptions.ApiKey must be set. Get a key at https://serper.dev.", nameof(options));

        var utilities = new SerperUtilities(http, options, logger ?? NullLogger.Instance);
        Search = new SearchData(utilities);
        News = new NewsData(utilities);
        Images = new ImagesData(utilities);
        Videos = new VideosData(utilities);
        Places = new PlacesData(utilities);
        Shopping = new ShoppingData(utilities);
        Scholar = new ScholarData(utilities);
        Autocomplete = new AutocompleteData(utilities);
    }

    /// <summary>Google web search (<c>/search</c>).</summary>
    public SearchData Search { get; }

    /// <summary>Google News (<c>/news</c>).</summary>
    public NewsData News { get; }

    /// <summary>Google Images (<c>/images</c>).</summary>
    public ImagesData Images { get; }

    /// <summary>Google Videos (<c>/videos</c>).</summary>
    public VideosData Videos { get; }

    /// <summary>Google Places (<c>/places</c>).</summary>
    public PlacesData Places { get; }

    /// <summary>Google Shopping (<c>/shopping</c>).</summary>
    public ShoppingData Shopping { get; }

    /// <summary>Google Scholar (<c>/scholar</c>).</summary>
    public ScholarData Scholar { get; }

    /// <summary>Google autocomplete (<c>/autocomplete</c>).</summary>
    public AutocompleteData Autocomplete { get; }

    private static SerperOptions WithKey(string apiKey, SerperOptions? options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
        var copy = new SerperOptions();
        options?.CopyTo(copy);
        copy.ApiKey = apiKey;
        return copy;
    }

    private static HttpClient CreateHttpClient() =>
        HttpPipeline.CreateClient(
            new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(2) },
            new HttpPipelineOptions { Retry = new RetryAfterOptions { MaxAttempts = 3 } });
}
