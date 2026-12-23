using DeepSigma.DataAccess.Web;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.SerpApi.Internal;

namespace DeepSigma.DataAccess.WebSearch.SerpApi;

/// <summary>
/// The SerpApi Search API (<c>/search.json</c>). Each search that is not served from SerpApi's one-hour cache costs
/// one search credit.
/// </summary>
public sealed class SearchData : AbstractDataAPI
{
    /// <summary>The endpoint path.</summary>
    public const string Endpoint = "search.json";

    internal SearchData(SerpApiUtilities utilities) : base(utilities)
    {
    }

    /// <summary>Searches Google (<c>engine=google</c>), whatever <see cref="SerpApiSearchOptions.Engine"/> says.</summary>
    /// <param name="query">The search terms (<c>q</c>). Cannot be null or whitespace.</param>
    /// <param name="options">
    /// Shared options, or a <see cref="SerpApiSearchOptions"/> for SerpApi extras; <see langword="null"/> for defaults.
    /// See <see cref="SerpApiSearchOptions"/> for the mapping.
    /// </param>
    /// <param name="cancellationToken">Cancels the search.</param>
    /// <returns>The Google response. <see cref="SerpApiSearchResponse.OrganicResults"/> is empty when nothing was found.</returns>
    /// <exception cref="ArgumentException"><paramref name="query"/> is null or whitespace.</exception>
    /// <exception cref="WebSearchException">The search failed; see <see cref="SerpApiResponseGuard"/> for the mapping.</exception>
    public Task<GoogleSearchResponse?> GetGoogleSearch(string query, WebSearchOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);
        var url = SerpApiQueryBuilder.Apply(Url(Endpoint), query, options, SerpApiSearchOptions.DefaultEngine).Build();
        return Utilities.GetAPIData(url, Endpoint, GetGoogleSearchFromJson, cancellationToken);
    }

    /// <summary>Parses a Google engine response. Throws on a SerpApi error body (other than "no results").</summary>
    /// <param name="json">The raw JSON.</param>
    /// <exception cref="System.Text.Json.JsonException">The JSON is malformed or does not match the model.</exception>
    /// <exception cref="WebSearchException">The JSON is a SerpApi error.</exception>
    public static GoogleSearchResponse? GetGoogleSearchFromJson(string json) =>
        Serializer.LoadFromJson<GoogleSearchResponse>(json, SerpApiJsonContext.JsonOptions, SerpApiResponseGuard.Guard);

    /// <summary>
    /// Searches with the engine in <see cref="SerpApiSearchOptions.Engine"/> (default <c>google</c>) and returns the
    /// shape most engines share. Engine-specific blocks are in <see cref="SerpApiSearchResponse.AdditionalData"/>.
    /// </summary>
    /// <param name="query">The search terms (<c>q</c>). Cannot be null or whitespace.</param>
    /// <param name="options">Shared options, or a <see cref="SerpApiSearchOptions"/>; <see langword="null"/> for defaults.</param>
    /// <param name="cancellationToken">Cancels the search.</param>
    /// <exception cref="ArgumentException"><paramref name="query"/> is null or whitespace.</exception>
    /// <exception cref="WebSearchException">The search failed.</exception>
    public Task<SerpApiSearchResponse?> GetSearch(string query, WebSearchOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);
        var url = SerpApiQueryBuilder.Apply(Url(Endpoint), query, options).Build();
        return Utilities.GetAPIData(url, Endpoint, GetSearchFromJson, cancellationToken);
    }

    /// <summary>Parses any engine's response into the shared shape. Throws on a SerpApi error body (other than "no results").</summary>
    /// <param name="json">The raw JSON.</param>
    /// <exception cref="System.Text.Json.JsonException">The JSON is malformed or does not match the model.</exception>
    /// <exception cref="WebSearchException">The JSON is a SerpApi error.</exception>
    public static SerpApiSearchResponse? GetSearchFromJson(string json) =>
        Serializer.LoadFromJson<SerpApiSearchResponse>(json, SerpApiJsonContext.JsonOptions, SerpApiResponseGuard.Guard);

    /// <summary>
    /// Runs a search with any engine and raw parameters and returns the raw JSON, for engines or blocks this package
    /// does not model.
    /// </summary>
    /// <param name="engine">The SerpApi engine, e.g. <c>youtube</c> or <c>google_maps</c>.</param>
    /// <param name="parameters">The engine's parameters (e.g. <c>search_query</c>). <c>api_key</c> is added for you and cannot be overridden.</param>
    /// <param name="cancellationToken">Cancels the search.</param>
    /// <returns>The raw JSON body, already checked for SerpApi errors.</returns>
    /// <exception cref="ArgumentException"><paramref name="engine"/> is null or whitespace.</exception>
    /// <exception cref="WebSearchException">The search failed.</exception>
    public Task<string> GetSearchJson(string engine, IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(engine);
        ArgumentNullException.ThrowIfNull(parameters);
        var url = Url(Endpoint).Add("engine", engine.Trim()).AddRange(parameters).Build();
        return Utilities.GetJson(url, Endpoint, cancellationToken);
    }
}
