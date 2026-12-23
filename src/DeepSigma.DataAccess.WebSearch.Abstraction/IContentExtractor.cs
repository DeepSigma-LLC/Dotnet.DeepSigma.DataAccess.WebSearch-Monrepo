namespace DeepSigma.DataAccess.WebSearch.Abstraction;

/// <summary>
/// Extracts readable content (title, main text, byline, ...) from a fetched page.
/// </summary>
public interface IContentExtractor
{
    /// <summary>Extracts the readable content of <paramref name="page"/>.</summary>
    /// <param name="page">The fetched page. Its <see cref="FetchedPage.EffectiveUrl"/> is used to resolve relative links.</param>
    /// <param name="cancellationToken">Cancels the extraction.</param>
    /// <returns>
    /// The extracted content. When nothing readable is found the result has an empty
    /// <see cref="ExtractedContent.MainText"/> rather than an exception.
    /// </returns>
    Task<ExtractedContent> ExtractAsync(FetchedPage page, CancellationToken cancellationToken = default);
}
