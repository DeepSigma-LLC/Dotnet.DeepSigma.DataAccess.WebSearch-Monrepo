using DeepSigma.DataAccess.WebSearch.Abstraction;

namespace DeepSigma.DataAccess.WebSearch.Client;

/// <summary>The result of <see cref="WebSearchClient.SearchAndExtractAsync"/>.</summary>
/// <param name="Query">The query that was searched.</param>
/// <param name="Provider">The name of the provider that was searched.</param>
/// <param name="Hits">The search hits, in rank order.</param>
/// <param name="Pages">One result per hit, in the same order as <paramref name="Hits"/>.</param>
public sealed record WebSearchResponse(
    string Query,
    string Provider,
    IReadOnlyList<SearchHit> Hits,
    IReadOnlyList<PageResult> Pages)
{
    /// <summary>The pages that were extracted, in rank order.</summary>
    public IEnumerable<ExtractedPage> Extracted => Pages.Select(p => p.Value).OfType<ExtractedPage>();

    /// <summary>The pages that failed, in rank order.</summary>
    public IEnumerable<PageFailure> Failed => Pages.Select(p => p.Value).OfType<PageFailure>();
}
