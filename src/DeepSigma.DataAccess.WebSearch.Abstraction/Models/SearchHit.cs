namespace DeepSigma.DataAccess.WebSearch.Abstraction;

/// <summary>
/// A single search result returned by an <see cref="IWebSearchProvider"/>, in a provider-neutral shape.
/// </summary>
/// <remarks>
/// Only <see cref="Url"/>, <see cref="Title"/>, <see cref="Snippet"/> and <see cref="Provider"/> are
/// guaranteed. Every other property is filled when the provider reports it and is <see langword="null"/>
/// (or empty) otherwise. Provider-specific fields that have no typed property go in
/// <see cref="AdditionalData"/>.
/// </remarks>
/// <param name="Url">The absolute URL of the result. Cannot be null or whitespace.</param>
/// <param name="Title">The result title, when the provider reports one.</param>
/// <param name="Snippet">A short description or excerpt of the page, when the provider reports one.</param>
/// <param name="Provider">
/// The name of the <see cref="IWebSearchProvider"/> that returned the hit (its <see cref="IWebSearchProvider.Name"/>),
/// e.g. <c>searxng</c>, <c>brave</c> or <c>serpapi</c>.
/// </param>
public sealed record SearchHit(string Url, string? Title, string? Snippet, string Provider)
{
    private static readonly IReadOnlyDictionary<string, object?> NoData = new Dictionary<string, object?>();

    /// <summary>The absolute URL of the result.</summary>
    // The initializer runs RequireText too: a property initializer bypasses the init accessor.
    public string Url { get; init => field = RequireText(value, nameof(Url)); } = RequireText(Url, nameof(Url));

    /// <summary>The name of the provider that returned the hit.</summary>
    public string Provider { get; init => field = RequireText(value, nameof(Provider)); } = RequireText(Provider, nameof(Provider));

    /// <summary>
    /// The 1-based position of the hit in the provider's result list for this request.
    /// Comparable across providers even when <see cref="Score"/> is not.
    /// </summary>
    public int? Rank { get; init; }

    /// <summary>
    /// A provider-specific relevance score, when the provider reports one (e.g. SearXNG).
    /// Scores are not comparable across providers; use <see cref="Rank"/> for that.
    /// </summary>
    public double? Score { get; init; }

    /// <summary>
    /// The underlying search engine that produced the hit, when the provider is a meta-search service
    /// (e.g. <c>bing</c> behind SearXNG, or <c>google</c> behind SerpApi).
    /// </summary>
    public string? Engine { get; init; }

    /// <summary>All engines that returned this hit, when the provider merges results across engines.</summary>
    public IReadOnlyList<string> Engines { get; init; } = [];

    /// <summary>When the page was published or last modified, as reported by the provider.</summary>
    public DateTimeOffset? PublishedAt { get; init; }

    /// <summary>When the provider returned this hit (UTC).</summary>
    public DateTimeOffset RetrievedAt { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>The provider's category for the hit, e.g. <c>general</c>, <c>news</c> or <c>videos</c>.</summary>
    public string? Category { get; init; }

    /// <summary>A shortened, human-readable form of the URL for display.</summary>
    public string? DisplayUrl { get; init; }

    /// <summary>The author or source name, when reported.</summary>
    public string? Author { get; init; }

    /// <summary>A thumbnail image URL, when reported.</summary>
    public string? ThumbnailUrl { get; init; }

    /// <summary>A full-size image URL (image results), when reported.</summary>
    public string? ImageUrl { get; init; }

    /// <summary>An embeddable player URL (video results), when reported.</summary>
    public string? EmbedUrl { get; init; }

    /// <summary>Provider-specific values that have no typed property. Never null.</summary>
    public IReadOnlyDictionary<string, object?> AdditionalData { get; init; } = NoData;

    private static string RequireText(string value, string name) =>
        string.IsNullOrWhiteSpace(value) ? throw new ArgumentException($"A search hit needs a {name}.", name) : value;
}
