using DeepSigma.DataAccess.WebSearch.Abstraction;

namespace DeepSigma.DataAccess.WebSearch.Client;

/// <summary>A search hit whose page was fetched and extracted successfully.</summary>
/// <param name="Hit">The search hit.</param>
/// <param name="Content">The content extracted from the hit's page.</param>
public sealed record ExtractedPage(SearchHit Hit, ExtractedContent Content);

/// <summary>A search hit whose page could not be fetched or extracted.</summary>
/// <param name="Hit">The search hit.</param>
/// <param name="Error">What went wrong, e.g. an HTTP 404 or a timeout from the page fetcher.</param>
public sealed record PageFailure(SearchHit Hit, Exception Error);

/// <summary>
/// The outcome of processing one search hit: either an <see cref="ExtractedPage"/> or a <see cref="PageFailure"/>.
/// </summary>
/// <remarks>
/// Handle both cases with a <c>switch</c>; the compiler checks that you covered them:
/// <code>
/// string line = result switch
/// {
///     ExtractedPage page => page.Content.Title ?? page.Hit.Url,
///     PageFailure failure => $"failed: {failure.Error.Message}",
///     null => "",   // only a default(PageResult) is empty; results from WebSearchClient never are
/// };
/// </code>
/// </remarks>
public union PageResult(ExtractedPage, PageFailure)
{
    /// <summary>The search hit this result is for.</summary>
    /// <exception cref="InvalidOperationException">The value is an empty <c>default(PageResult)</c>.</exception>
    public SearchHit Hit => this switch
    {
        ExtractedPage page => page.Hit,
        PageFailure failure => failure.Hit,
        null => throw new InvalidOperationException("This PageResult is empty."),
    };

    /// <summary><see langword="true"/> when the page was extracted (the value is an <see cref="ExtractedPage"/>).</summary>
    public bool Succeeded => this is ExtractedPage;
}
