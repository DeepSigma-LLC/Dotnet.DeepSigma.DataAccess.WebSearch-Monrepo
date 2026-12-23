using DeepSigma.DataAccess.WebSearch.Abstraction;

namespace DeepSigma.DataAccess.WebSearch.Tavily;

/// <summary>
/// Search options for Tavily: the shared <see cref="WebSearchOptions"/> plus Tavily-only settings, for use with
/// <see cref="TavilySearchProvider"/>.
/// </summary>
/// <remarks>
/// How the shared options map to Tavily's Search API:
/// <list type="bullet">
///   <item><see cref="WebSearchOptions.Page"/>: Tavily has no paging. Page 1 searches; any later page returns no hits
///     without sending a request (and spends no credit).</item>
///   <item><see cref="WebSearchOptions.ResultsPerPage"/> → <c>max_results</c>, capped at 20 (Tavily's maximum).</item>
///   <item><see cref="WebSearchOptions.Language"/> → <c>language</c> (ISO 639-1). Tavily boosts the language rather than
///     filtering by it.</item>
///   <item><see cref="WebSearchOptions.Country"/> → <c>country</c>, converted from ISO 3166-1 to Tavily's country name with
///     <see cref="TavilyCountries.Resolve(string?)"/>. Sent only for the general topic; ignored for unsupported
///     countries and for the news and finance topics.</item>
///   <item><see cref="WebSearchOptions.SafeSearch"/> → <c>safe_search</c>: <see langword="false"/> for Off, <see langword="true"/>
///     for Moderate and Strict (Tavily has a single level). Ignored for fast and ultra-fast depth, which do not support it.</item>
///   <item><see cref="WebSearchOptions.TimeRange"/> → <c>time_range</c> (<c>day</c>/<c>week</c>/<c>month</c>/<c>year</c>).</item>
/// </list>
/// </remarks>
public sealed record TavilySearchOptions : WebSearchOptions
{
    /// <summary>Search depth (<c>search_depth</c>). <see langword="null"/> uses Tavily's default, basic (1 credit); advanced costs 2.</summary>
    public TavilySearchDepth? SearchDepth { get; init; }

    /// <summary>Search topic (<c>topic</c>). <see langword="null"/> uses Tavily's default, general.</summary>
    public TavilyTopic? Topic { get; init; }

    /// <summary>Add an LLM-generated answer (<c>include_answer</c>); it is put on the first hit's <c>answer</c> additional data.</summary>
    public TavilyAnswerMode? IncludeAnswer { get; init; }

    /// <summary>Add each page's cleaned content (<c>include_raw_content</c>); it is put on each hit's <c>raw_content</c> additional data.</summary>
    public TavilyContentFormat? IncludeRawContent { get; init; }

    /// <summary>Content chunks per source, 1–3 (<c>chunks_per_source</c>), which make up each hit's snippet.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is outside 1–3.</exception>
    public int? ChunksPerSource
    {
        get;
        init => field = value is null or (>= 1 and <= 3)
            ? value
            : throw new ArgumentOutOfRangeException(nameof(ChunksPerSource), value, "ChunksPerSource must be between 1 and 3.");
    }

    /// <summary>Domains to restrict results to (<c>include_domains</c>), at most 300.</summary>
    public IReadOnlyList<string>? IncludeDomains { get; init; }

    /// <summary>Domains to exclude (<c>exclude_domains</c>), at most 150.</summary>
    public IReadOnlyList<string>? ExcludeDomains { get; init; }

    /// <summary>Add each result's images (<c>include_images</c>); the first becomes <see cref="SearchHit.ImageUrl"/>.</summary>
    public bool? IncludeImages { get; init; }

    /// <summary>Add each result's favicon (<c>include_favicon</c>); it becomes <see cref="SearchHit.ThumbnailUrl"/>.</summary>
    public bool? IncludeFavicon { get; init; }

    /// <summary>Only results containing the query's quoted phrases verbatim (<c>exact_match</c>).</summary>
    public bool? ExactMatch { get; init; }

    /// <summary>Only results published or updated on or after this date (<c>start_date</c>).</summary>
    public DateOnly? StartDate { get; init; }

    /// <summary>Only results published or updated on or before this date (<c>end_date</c>).</summary>
    public DateOnly? EndDate { get; init; }
}
