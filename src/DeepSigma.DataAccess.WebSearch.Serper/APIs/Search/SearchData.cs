using DeepSigma.DataAccess.WebSearch.Abstraction;

namespace DeepSigma.DataAccess.WebSearch.Serper;

/// <summary>
/// Google web search: organic results, knowledge graph, answer box, people also ask, top stories and related searches (<c>POST /search</c>). Each request costs Serper credits; see <see cref="SerperResponse.Credits"/>.
/// </summary>
public sealed class SearchData : AbstractDataAPI
{
    /// <summary>The endpoint path.</summary>
    public const string Endpoint = "search";

    internal SearchData(Internal.SerperUtilities utilities) : base(utilities)
    {
    }

    /// <summary>Google web search: organic results, knowledge graph, answer box, people also ask, top stories and related searches.</summary>
    /// <param name="query">The search terms (<c>q</c>). Cannot be null or whitespace.</param>
    /// <param name="options">
    /// Shared options, or a <see cref="SerperSearchOptions"/> for Serper extras; <see langword="null"/> for defaults.
    /// See <see cref="SerperSearchOptions"/> for the mapping.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ArgumentException"><paramref name="query"/> is null or whitespace.</exception>
    /// <exception cref="WebSearchException">The request failed; see <see cref="SerperResponseGuard"/> for the mapping.</exception>
    public Task<SerperSearchResponse?> GetSearch(string query, WebSearchOptions? options = null, CancellationToken cancellationToken = default) =>
        Post(Endpoint, query, options, GetSearchFromJson, cancellationToken);

    /// <summary>Parses a <c>/search</c> response. Throws on a Serper error body.</summary>
    /// <param name="json">The raw JSON.</param>
    /// <exception cref="System.Text.Json.JsonException">The JSON is malformed or does not match the model.</exception>
    /// <exception cref="WebSearchException">The JSON is a Serper error.</exception>
    public static SerperSearchResponse? GetSearchFromJson(string json) => Parse<SerperSearchResponse>(json);
}
