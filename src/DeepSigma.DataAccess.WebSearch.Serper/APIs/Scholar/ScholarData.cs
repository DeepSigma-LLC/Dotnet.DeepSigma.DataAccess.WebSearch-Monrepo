using DeepSigma.DataAccess.WebSearch.Abstraction;

namespace DeepSigma.DataAccess.WebSearch.Serper;

/// <summary>
/// Google Scholar search (<c>POST /scholar</c>). Each request costs Serper credits; see <see cref="SerperResponse.Credits"/>.
/// </summary>
public sealed class ScholarData : AbstractDataAPI
{
    /// <summary>The endpoint path.</summary>
    public const string Endpoint = "scholar";

    internal ScholarData(Internal.SerperUtilities utilities) : base(utilities)
    {
    }

    /// <summary>Google Scholar search.</summary>
    /// <param name="query">The search terms (<c>q</c>). Cannot be null or whitespace.</param>
    /// <param name="options">
    /// Shared options, or a <see cref="SerperSearchOptions"/> for Serper extras; <see langword="null"/> for defaults.
    /// See <see cref="SerperSearchOptions"/> for the mapping.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ArgumentException"><paramref name="query"/> is null or whitespace.</exception>
    /// <exception cref="WebSearchException">The request failed; see <see cref="SerperResponseGuard"/> for the mapping.</exception>
    public Task<SerperScholarResponse?> GetScholarSearch(string query, WebSearchOptions? options = null, CancellationToken cancellationToken = default) =>
        Post(Endpoint, query, options, GetScholarSearchFromJson, cancellationToken);

    /// <summary>Parses a <c>/scholar</c> response. Throws on a Serper error body.</summary>
    /// <param name="json">The raw JSON.</param>
    /// <exception cref="System.Text.Json.JsonException">The JSON is malformed or does not match the model.</exception>
    /// <exception cref="WebSearchException">The JSON is a Serper error.</exception>
    public static SerperScholarResponse? GetScholarSearchFromJson(string json) => Parse<SerperScholarResponse>(json);
}
