namespace DeepSigma.DataAccess.WebSearch.Abstraction;

/// <summary>
/// A search backend that turns a query into ranked <see cref="SearchHit"/>s, such as SearXNG, Brave or SerpApi.
/// Implementations are interchangeable: code written against this interface works with any of them.
/// </summary>
public interface IWebSearchProvider
{
    /// <summary>
    /// A short, stable, lower-case name for the provider (e.g. <c>searxng</c>). Recorded on every
    /// <see cref="SearchHit.Provider"/> and used as the DI service key.
    /// </summary>
    string Name { get; }

    /// <summary>Searches for <paramref name="query"/>.</summary>
    /// <param name="query">The search terms. Cannot be null or whitespace.</param>
    /// <param name="options">
    /// Search options, or <see langword="null"/> for the provider's defaults. Pass the provider's derived options
    /// type (e.g. <c>SearxngSearchOptions</c>) to use provider-specific features.
    /// </param>
    /// <param name="cancellationToken">Cancels the search.</param>
    /// <returns>The hits in the provider's rank order. Empty when the search succeeded but found nothing.</returns>
    /// <exception cref="ArgumentException"><paramref name="query"/> is null or whitespace.</exception>
    /// <exception cref="WebSearchException">The search failed; the subtype says why.</exception>
    Task<IReadOnlyList<SearchHit>> SearchAsync(string query, WebSearchOptions? options = null, CancellationToken cancellationToken = default);
}
