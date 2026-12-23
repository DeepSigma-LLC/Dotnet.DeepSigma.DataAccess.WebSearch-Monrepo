namespace DeepSigma.DataAccess.WebSearch.Tavily;

/// <summary>
/// A Tavily Extract request (<c>POST /extract</c>): the cleaned content of up to 20 URLs.
/// <see langword="null"/> properties are left out so Tavily applies its default.
/// </summary>
/// <remarks>Costs 1 credit per 5 successful URLs at basic depth, 2 at advanced. Failed URLs are not charged.</remarks>
public sealed record TavilyExtractRequest
{
    /// <summary>The most URLs one request accepts: 20.</summary>
    public const int MaxUrls = 20;

    /// <summary>Creates a request for <paramref name="urls"/>.</summary>
    /// <param name="urls">1–20 URLs to extract.</param>
    /// <exception cref="ArgumentException">No URLs, more than 20, or a blank URL.</exception>
    public TavilyExtractRequest(params IEnumerable<string> urls)
    {
        Urls = [.. urls];
    }

    /// <summary>The URLs to extract, 1–<see cref="MaxUrls"/> (<c>urls</c>).</summary>
    /// <exception cref="ArgumentException">No URLs, more than 20, or a blank URL.</exception>
    public IReadOnlyList<string> Urls
    {
        get;
        init
        {
            ArgumentNullException.ThrowIfNull(value);
            if (value.Count is 0 or > MaxUrls)
                throw new ArgumentException($"Urls must contain between 1 and {MaxUrls} URLs.", nameof(Urls));
            if (value.Any(string.IsNullOrWhiteSpace))
                throw new ArgumentException("Urls cannot contain null or blank values.", nameof(Urls));
            field = value;
        }
    }

    /// <summary>A query to rerank the extracted content against (<c>query</c>). Content is returned in chunks only when this is set.</summary>
    public string? Query { get; init; }

    /// <summary>Content chunks per URL, 1–5 (<c>chunks_per_source</c>). Only with <see cref="Query"/>. Tavily's default is 3.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is outside 1–5.</exception>
    public int? ChunksPerSource
    {
        get;
        init => field = value is null or (>= 1 and <= 5)
            ? value
            : throw new ArgumentOutOfRangeException(nameof(ChunksPerSource), value, "ChunksPerSource must be between 1 and 5.");
    }

    /// <summary>Extraction depth (<c>extract_depth</c>). Tavily's default is <see cref="TavilyExtractDepth.Basic"/>.</summary>
    public TavilyExtractDepth? ExtractDepth { get; init; }

    /// <summary>Add the images found on each page (<c>include_images</c>).</summary>
    public bool? IncludeImages { get; init; }

    /// <summary>Add each page's favicon URL (<c>include_favicon</c>).</summary>
    public bool? IncludeFavicon { get; init; }

    /// <summary>Add each page's published date (<c>include_published_date</c>, beta).</summary>
    public bool? IncludePublishedDate { get; init; }

    /// <summary>Content format (<c>format</c>). Tavily's default is <see cref="TavilyContentFormat.Markdown"/>.</summary>
    public TavilyContentFormat? Format { get; init; }

    /// <summary>
    /// Server-side timeout, 1–60 seconds (<c>timeout</c>). Tavily's default is 10 s at basic depth and 30 s at advanced.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is outside 1–60 seconds.</exception>
    public TimeSpan? Timeout
    {
        get;
        init => field = value is null || (value >= TimeSpan.FromSeconds(1) && value <= TimeSpan.FromSeconds(60))
            ? value
            : throw new ArgumentOutOfRangeException(nameof(Timeout), value, "Timeout must be between 1 and 60 seconds.");
    }

    /// <summary>Add credit usage to the response (<c>include_usage</c>).</summary>
    public bool? IncludeUsage { get; init; }
}
