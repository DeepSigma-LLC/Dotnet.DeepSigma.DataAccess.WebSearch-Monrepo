namespace DeepSigma.DataAccess.WebSearch.Tavily;

/// <summary>
/// Settings shared by <see cref="TavilyMapRequest"/> and <see cref="TavilyCrawlRequest"/>: where to start and how far
/// to traverse. <see langword="null"/> properties are left out so Tavily applies its default.
/// </summary>
public abstract record TavilySiteRequest
{
    /// <summary>Creates a request starting at <paramref name="url"/>.</summary>
    /// <param name="url">The root URL, e.g. <c>docs.tavily.com</c>. Cannot be null or whitespace.</param>
    /// <exception cref="ArgumentException"><paramref name="url"/> is null or whitespace.</exception>
    private protected TavilySiteRequest(string url)
    {
        Url = url;
    }

    /// <summary>The root URL to start from (<c>url</c>), e.g. <c>docs.tavily.com</c>.</summary>
    /// <exception cref="ArgumentException">The value is null or whitespace.</exception>
    public string Url
    {
        get;
        init => field = !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : throw new ArgumentException("Url cannot be null or whitespace.", nameof(Url));
    }

    /// <summary>Natural-language guidance for which pages to follow (<c>instructions</c>). Doubles the mapping cost.</summary>
    public string? Instructions { get; init; }

    /// <summary>How many links deep to go from the root, 1–5 (<c>max_depth</c>). Tavily's default is 1.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is outside 1–5.</exception>
    public int? MaxDepth
    {
        get;
        init => field = value is null or (>= 1 and <= 5)
            ? value
            : throw new ArgumentOutOfRangeException(nameof(MaxDepth), value, "MaxDepth must be between 1 and 5.");
    }

    /// <summary>Links followed per page, 1–500 (<c>max_breadth</c>). Tavily's default is 20.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is outside 1–500.</exception>
    public int? MaxBreadth
    {
        get;
        init => field = value is null or (>= 1 and <= 500)
            ? value
            : throw new ArgumentOutOfRangeException(nameof(MaxBreadth), value, "MaxBreadth must be between 1 and 500.");
    }

    /// <summary>Total pages processed before stopping, 1 or more (<c>limit</c>). Tavily's default is 50.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is less than 1.</exception>
    public int? Limit
    {
        get;
        init => field = value is null or >= 1
            ? value
            : throw new ArgumentOutOfRangeException(nameof(Limit), value, "Limit must be 1 or greater.");
    }

    /// <summary>Regular expressions; only URL paths matching one are kept (<c>select_paths</c>), e.g. <c>/docs/.*</c>.</summary>
    public IReadOnlyList<string>? SelectPaths { get; init; }

    /// <summary>Regular expressions; only domains matching one are kept (<c>select_domains</c>).</summary>
    public IReadOnlyList<string>? SelectDomains { get; init; }

    /// <summary>Regular expressions; URL paths matching one are skipped (<c>exclude_paths</c>).</summary>
    public IReadOnlyList<string>? ExcludePaths { get; init; }

    /// <summary>Regular expressions; domains matching one are skipped (<c>exclude_domains</c>).</summary>
    public IReadOnlyList<string>? ExcludeDomains { get; init; }

    /// <summary>Include links to other domains in the results (<c>allow_external</c>). Tavily's default is <see langword="true"/>.</summary>
    public bool? AllowExternal { get; init; }

    /// <summary>Server-side timeout, 10–150 seconds (<c>timeout</c>). Tavily's default is 150 s.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is outside 10–150 seconds.</exception>
    public TimeSpan? Timeout
    {
        get;
        init => field = value is null || (value >= TimeSpan.FromSeconds(10) && value <= TimeSpan.FromSeconds(150))
            ? value
            : throw new ArgumentOutOfRangeException(nameof(Timeout), value, "Timeout must be between 10 and 150 seconds.");
    }

    /// <summary>Add credit usage to the response (<c>include_usage</c>).</summary>
    public bool? IncludeUsage { get; init; }
}

/// <summary>
/// A Tavily Map request (<c>POST /map</c>): discovers a site's URLs without extracting content.
/// </summary>
/// <remarks>Costs 1 credit per 10 successful pages (2 with <see cref="TavilySiteRequest.Instructions"/>). Failed requests are not charged.</remarks>
public sealed record TavilyMapRequest : TavilySiteRequest
{
    /// <summary>Creates a Map request starting at <paramref name="url"/>.</summary>
    /// <param name="url">The root URL, e.g. <c>docs.tavily.com</c>.</param>
    /// <exception cref="ArgumentException"><paramref name="url"/> is null or whitespace.</exception>
    public TavilyMapRequest(string url) : base(url)
    {
    }
}

/// <summary>
/// A Tavily Crawl request (<c>POST /crawl</c>): traverses a site and extracts each page's content.
/// </summary>
/// <remarks>
/// Costs the Map cost (1 credit per 10 pages, 2 with instructions) plus the Extract cost (1 credit per 5 pages at
/// basic depth, 2 at advanced).
/// </remarks>
public sealed record TavilyCrawlRequest : TavilySiteRequest
{
    /// <summary>Creates a Crawl request starting at <paramref name="url"/>.</summary>
    /// <param name="url">The root URL, e.g. <c>docs.tavily.com</c>.</param>
    /// <exception cref="ArgumentException"><paramref name="url"/> is null or whitespace.</exception>
    public TavilyCrawlRequest(string url) : base(url)
    {
    }

    /// <summary>Content chunks per page, 1–5 (<c>chunks_per_source</c>). Only with instructions. Tavily's default is 3.</summary>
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

    /// <summary>Content format (<c>format</c>). Tavily's default is <see cref="TavilyContentFormat.Markdown"/>.</summary>
    public TavilyContentFormat? Format { get; init; }

    /// <summary>Add the images found on each page (<c>include_images</c>).</summary>
    public bool? IncludeImages { get; init; }

    /// <summary>Add each page's favicon URL (<c>include_favicon</c>).</summary>
    public bool? IncludeFavicon { get; init; }
}
