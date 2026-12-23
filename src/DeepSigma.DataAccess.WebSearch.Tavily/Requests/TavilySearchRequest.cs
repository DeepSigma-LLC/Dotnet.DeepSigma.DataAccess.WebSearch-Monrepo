using DeepSigma.DataAccess.WebSearch.Abstraction;

namespace DeepSigma.DataAccess.WebSearch.Tavily;

/// <summary>
/// A Tavily Search request (<c>POST /search</c>). Every property except <see cref="Query"/> is optional;
/// <see langword="null"/> leaves the parameter out so Tavily applies its default.
/// </summary>
/// <remarks>
/// Values outside Tavily's documented ranges are rejected when set. A basic search costs 1 credit, an advanced
/// search 2 (see <see cref="TavilySearchDepth"/>).
/// </remarks>
public sealed record TavilySearchRequest
{
    /// <summary>The largest <see cref="MaxResults"/> Tavily accepts: 20.</summary>
    public const int MaxResultsLimit = 20;

    /// <summary>The most <see cref="IncludeDomains"/> Tavily accepts: 300.</summary>
    public const int MaxIncludeDomains = 300;

    /// <summary>The most <see cref="ExcludeDomains"/> Tavily accepts: 150.</summary>
    public const int MaxExcludeDomains = 150;

    /// <summary>Creates a request for <paramref name="query"/>.</summary>
    /// <param name="query">The search query. Cannot be null or whitespace.</param>
    /// <exception cref="ArgumentException"><paramref name="query"/> is null or whitespace.</exception>
    public TavilySearchRequest(string query)
    {
        Query = query;
    }

    /// <summary>The search query (<c>query</c>).</summary>
    /// <exception cref="ArgumentException">The value is null or whitespace.</exception>
    public string Query
    {
        get;
        init => field = !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : throw new ArgumentException("Query cannot be null or whitespace.", nameof(Query));
    }

    /// <summary>Search depth (<c>search_depth</c>). Tavily's default is <see cref="TavilySearchDepth.Basic"/>.</summary>
    public TavilySearchDepth? SearchDepth { get; init; }

    /// <summary>Content chunks per source, 1–3 (<c>chunks_per_source</c>). Used by basic, advanced and fast searches. Tavily's default is 3.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is outside 1–3.</exception>
    public int? ChunksPerSource
    {
        get;
        init => field = value is null or (>= 1 and <= 3)
            ? value
            : throw new ArgumentOutOfRangeException(nameof(ChunksPerSource), value, "ChunksPerSource must be between 1 and 3.");
    }

    /// <summary>Maximum number of results, 0–<see cref="MaxResultsLimit"/> (<c>max_results</c>). Tavily's default is 10.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is outside 0–20.</exception>
    public int? MaxResults
    {
        get;
        init => field = value is null or (>= 0 and <= MaxResultsLimit)
            ? value
            : throw new ArgumentOutOfRangeException(nameof(MaxResults), value, $"MaxResults must be between 0 and {MaxResultsLimit}.");
    }

    /// <summary>The search topic (<c>topic</c>). Tavily's default is <see cref="TavilyTopic.General"/>.</summary>
    public TavilyTopic? Topic { get; init; }

    /// <summary>Only results published or updated within this range back from today (<c>time_range</c>).</summary>
    public TimeRange? TimeRange { get; init; }

    /// <summary>Only results published or updated on or after this date (<c>start_date</c>).</summary>
    public DateOnly? StartDate { get; init; }

    /// <summary>Only results published or updated on or before this date (<c>end_date</c>).</summary>
    public DateOnly? EndDate { get; init; }

    /// <summary>Return each result's <c>published_date</c> (<c>include_published_date</c>, beta). Always on for the news topic.</summary>
    public bool? IncludePublishedDate { get; init; }

    /// <summary>Apply <see cref="TimeRange"/>/<see cref="StartDate"/>/<see cref="EndDate"/> to the published date (<c>filter_by_published_date</c>).</summary>
    public bool? FilterByPublishedDate { get; init; }

    /// <summary>
    /// Content freshness, −1–720 (<c>max_age_hours</c>): 0 always fetches live, −1 never fetches live, 1–720 accepts a
    /// cached copy no older than that many hours. Non-paying plans may get HTTP 434 under load.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is outside −1–720.</exception>
    public int? MaxAgeHours
    {
        get;
        init => field = value is null or (>= -1 and <= 720)
            ? value
            : throw new ArgumentOutOfRangeException(nameof(MaxAgeHours), value, "MaxAgeHours must be between -1 and 720.");
    }

    /// <summary>Add an LLM-generated answer to the response (<c>include_answer</c>). <see langword="null"/> adds none.</summary>
    public TavilyAnswerMode? IncludeAnswer { get; init; }

    /// <summary>Add each result's cleaned page content in this format (<c>include_raw_content</c>). <see langword="null"/> adds none.</summary>
    public TavilyContentFormat? IncludeRawContent { get; init; }

    /// <summary>Add query-related images, and images per result (<c>include_images</c>).</summary>
    public bool? IncludeImages { get; init; }

    /// <summary>Add a description to each image (<c>include_image_descriptions</c>). Only with <see cref="IncludeImages"/>.</summary>
    public bool? IncludeImageDescriptions { get; init; }

    /// <summary>Add each result's favicon URL (<c>include_favicon</c>).</summary>
    public bool? IncludeFavicon { get; init; }

    /// <summary>Domains to restrict to (or prefer, see <see cref="IncludeDomainsMode"/>), at most 300 (<c>include_domains</c>).</summary>
    /// <exception cref="ArgumentOutOfRangeException">More than 300 domains.</exception>
    public IReadOnlyList<string>? IncludeDomains
    {
        get;
        init => field = value is null || value.Count <= MaxIncludeDomains
            ? value
            : throw new ArgumentOutOfRangeException(nameof(IncludeDomains), value.Count, $"IncludeDomains accepts at most {MaxIncludeDomains} domains.");
    }

    /// <summary>Domains to exclude, at most 150 (<c>exclude_domains</c>).</summary>
    /// <exception cref="ArgumentOutOfRangeException">More than 150 domains.</exception>
    public IReadOnlyList<string>? ExcludeDomains
    {
        get;
        init => field = value is null || value.Count <= MaxExcludeDomains
            ? value
            : throw new ArgumentOutOfRangeException(nameof(ExcludeDomains), value.Count, $"ExcludeDomains accepts at most {MaxExcludeDomains} domains.");
    }

    /// <summary>How <see cref="IncludeDomains"/> is applied (<c>include_domains_mode</c>). Tavily rejects it without <see cref="IncludeDomains"/>.</summary>
    public TavilyDomainsMode? IncludeDomainsMode { get; init; }

    /// <summary>
    /// Boost results from this country (<c>country</c>), as Tavily's lowercase English country name, e.g.
    /// <c>united states</c>. General topic only. <see cref="TavilyCountries.FromIsoCode(string)"/> converts ISO codes.
    /// </summary>
    public string? Country { get; init; }

    /// <summary>Boost results in this language (<c>language</c>): an ISO 639-1 code such as <c>en</c>, or an English name such as <c>french</c>.</summary>
    public string? Language { get; init; }

    /// <summary>Return only results in <see cref="Language"/> instead of boosting it (<c>filter_by_language</c>).</summary>
    public bool? FilterByLanguage { get; init; }

    /// <summary>Let Tavily pick topic and depth from the query (<c>auto_parameters</c>). May choose advanced depth (2 credits).</summary>
    public bool? AutoParameters { get; init; }

    /// <summary>Only return results that contain the quoted phrases in <see cref="Query"/> verbatim (<c>exact_match</c>).</summary>
    public bool? ExactMatch { get; init; }

    /// <summary>Add credit usage to the response (<c>include_usage</c>).</summary>
    public bool? IncludeUsage { get; init; }

    /// <summary>Filter out adult or unsafe content (<c>safe_search</c>). Not supported for fast or ultra-fast depth.</summary>
    public bool? SafeSearch { get; init; }
}
