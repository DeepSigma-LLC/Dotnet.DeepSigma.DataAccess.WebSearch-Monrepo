using DeepSigma.DataAccess.Web;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Tavily.Internal;

namespace DeepSigma.DataAccess.WebSearch.Tavily;

/// <summary>
/// The Tavily Search API (<c>POST /search</c>): web search tuned for LLM agents, with relevance scores, optional
/// answers and optional full page content. A basic search costs 1 credit, an advanced search 2.
/// </summary>
public sealed class SearchData : AbstractDataAPI
{
    /// <summary>The endpoint path.</summary>
    public const string Endpoint = "search";

    internal SearchData(TavilyUtilities utilities) : base(utilities)
    {
    }

    /// <summary>Searches for <paramref name="query"/> with Tavily's defaults (basic depth, general topic, 10 results).</summary>
    /// <param name="query">The search query. Cannot be null or whitespace.</param>
    /// <param name="cancellationToken">Cancels the search.</param>
    /// <exception cref="ArgumentException"><paramref name="query"/> is null or whitespace.</exception>
    /// <exception cref="WebSearchException">The search failed; see <see cref="TavilyResponseGuard"/> for the mapping.</exception>
    public Task<TavilySearchResponse?> GetSearch(string query, CancellationToken cancellationToken = default) =>
        GetSearch(new TavilySearchRequest(query), cancellationToken);

    /// <summary>Runs a search with every Tavily option available.</summary>
    /// <param name="request">The search request.</param>
    /// <param name="cancellationToken">Cancels the search.</param>
    /// <returns>The response. <see cref="TavilySearchResponse.Results"/> is empty when nothing was found.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="request"/> is null.</exception>
    /// <exception cref="WebSearchException">The search failed; see <see cref="TavilyResponseGuard"/> for the mapping.</exception>
    public Task<TavilySearchResponse?> GetSearch(TavilySearchRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return Utilities.PostAPIData(Endpoint, SearchBody.From(request), TavilyJsonContext.Default.SearchBody, GetSearchFromJson, cancellationToken);
    }

    /// <summary>Parses a Search response. Throws on a Tavily error body.</summary>
    /// <param name="json">The raw JSON.</param>
    /// <exception cref="System.Text.Json.JsonException">The JSON is malformed or does not match the model.</exception>
    /// <exception cref="WebSearchException">The JSON is a Tavily error.</exception>
    public static TavilySearchResponse? GetSearchFromJson(string json) =>
        Serializer.LoadFromJson<TavilySearchResponse>(json, TavilyJsonContext.JsonOptions, TavilyResponseGuard.Guard);
}
