using DeepSigma.DataAccess.WebSearch.Abstraction;

namespace DeepSigma.DataAccess.WebSearch.Serper;

/// <summary>
/// Google autocomplete suggestions (<c>POST /autocomplete</c>). Each request costs Serper credits; see <see cref="SerperResponse.Credits"/>.
/// </summary>
public sealed class AutocompleteData : AbstractDataAPI
{
    /// <summary>The endpoint path.</summary>
    public const string Endpoint = "autocomplete";

    internal AutocompleteData(Internal.SerperUtilities utilities) : base(utilities)
    {
    }

    /// <summary>Google autocomplete suggestions.</summary>
    /// <param name="query">The search terms (<c>q</c>). Cannot be null or whitespace.</param>
    /// <param name="options">
    /// Shared options, or a <see cref="SerperSearchOptions"/> for Serper extras; <see langword="null"/> for defaults.
    /// See <see cref="SerperSearchOptions"/> for the mapping.
    /// Only <c>gl</c>, <c>hl</c> and <c>location</c> are sent; paging and time filters do not apply.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ArgumentException"><paramref name="query"/> is null or whitespace.</exception>
    /// <exception cref="WebSearchException">The request failed; see <see cref="SerperResponseGuard"/> for the mapping.</exception>
    public Task<SerperAutocompleteResponse?> GetAutocomplete(string query, WebSearchOptions? options = null, CancellationToken cancellationToken = default) =>
        Post(Endpoint, query, options, GetAutocompleteFromJson, cancellationToken, paged: false);

    /// <summary>Parses a <c>/autocomplete</c> response. Throws on a Serper error body.</summary>
    /// <param name="json">The raw JSON.</param>
    /// <exception cref="System.Text.Json.JsonException">The JSON is malformed or does not match the model.</exception>
    /// <exception cref="WebSearchException">The JSON is a Serper error.</exception>
    public static SerperAutocompleteResponse? GetAutocompleteFromJson(string json) => Parse<SerperAutocompleteResponse>(json);
}
