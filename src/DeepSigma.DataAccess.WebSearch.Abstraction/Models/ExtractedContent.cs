namespace DeepSigma.DataAccess.WebSearch.Abstraction;

/// <summary>
/// Readable content extracted from a <see cref="FetchedPage"/> by an <see cref="IContentExtractor"/>.
/// </summary>
/// <param name="Page">The page the content was extracted from.</param>
/// <param name="MainText">
/// The main text of the page with navigation, ads and other boilerplate removed.
/// Empty when nothing readable was found (often a page that renders with JavaScript).
/// </param>
public sealed record ExtractedContent(FetchedPage Page, string MainText)
{
    private static readonly IReadOnlyDictionary<string, object?> NoData = new Dictionary<string, object?>();

    /// <summary>The page title, when found.</summary>
    public string? Title { get; init; }

    /// <summary>A short excerpt or description of the page, when found.</summary>
    public string? Excerpt { get; init; }

    /// <summary>The author or byline, when found.</summary>
    public string? Byline { get; init; }

    /// <summary>The page's language code (e.g. <c>en</c>), when found.</summary>
    public string? Language { get; init; }

    /// <summary>When the content was published, when found.</summary>
    public DateTimeOffset? PublishedAt { get; init; }

    /// <summary>Extractor-specific values that have no typed property. Never null.</summary>
    public IReadOnlyDictionary<string, object?> AdditionalData { get; init; } = NoData;

    /// <summary>The URL the content came from (<see cref="FetchedPage.EffectiveUrl"/>).</summary>
    public Uri Url => Page.EffectiveUrl;

    /// <summary><see langword="true"/> when <see cref="MainText"/> is non-empty.</summary>
    public bool HasText => MainText.Length > 0;
}
