using DeepSigma.DataAccess.WebSearch.Abstraction;

namespace DeepSigma.DataAccess.WebSearch.Serper;

/// <summary>
/// Search options for Serper: the shared <see cref="WebSearchOptions"/> plus Serper-only settings.
/// </summary>
/// <remarks>
/// How the shared options map to the Serper request body:
/// <list type="bullet">
///   <item><see cref="WebSearchOptions.Page"/> → <c>page</c> (sent for pages after the first).</item>
///   <item><see cref="WebSearchOptions.ResultsPerPage"/> → <c>num</c>, rounded up to the nearest size Serper accepts
///     (<see cref="AllowedPageSizes"/>: 10, 20, 30, 40, 50, 100). <see cref="SerperSearchProvider"/> trims the hits back
///     to the size asked for and keeps pages aligned; the native client returns what Serper returns.</item>
///   <item><see cref="WebSearchOptions.Language"/> → <c>hl</c>.</item>
///   <item><see cref="WebSearchOptions.Country"/> → <c>gl</c>.</item>
///   <item><see cref="WebSearchOptions.TimeRange"/> → <c>tbs=qdr:d|w|m|y</c> (overridden by <see cref="Freshness"/> and <see cref="Tbs"/>).</item>
///   <item><see cref="WebSearchOptions.SafeSearch"/> → <b>ignored</b>: Serper has no safe-search parameter.</item>
/// </list>
/// The autocomplete endpoint only takes <c>q</c>, <c>gl</c>, <c>hl</c> and <c>location</c>; the other options are not
/// sent there.
/// </remarks>
public sealed record SerperSearchOptions : WebSearchOptions
{
    /// <summary>The page sizes (<c>num</c>) Serper accepts.</summary>
    public static IReadOnlyList<int> AllowedPageSizes { get; } = [10, 20, 30, 40, 50, 100];

    /// <summary>
    /// Where the search should originate (<c>location</c>), e.g. <c>Austin, Texas, United States</c>. Serper resolves
    /// it to a Google location; combine it with <see cref="WebSearchOptions.Country"/> for best results.
    /// </summary>
    public string? Location { get; init; }

    /// <summary>
    /// Whether Google may autocorrect the query (<c>autocorrect</c>). <see langword="null"/> uses Serper's default
    /// (on); <see langword="false"/> searches the exact spelling.
    /// </summary>
    public bool? Autocorrect { get; init; }

    /// <summary>
    /// A recency filter that overrides <see cref="WebSearchOptions.TimeRange"/> and also offers
    /// <see cref="SerperTimeRange.Hour"/>.
    /// </summary>
    public SerperTimeRange? Freshness { get; init; }

    /// <summary>
    /// A raw Google <c>tbs</c> value sent as-is, e.g. <c>cdr:1,cd_min:1/1/2024,cd_max:6/30/2024</c> for a custom date
    /// range. Overrides <see cref="Freshness"/> and <see cref="WebSearchOptions.TimeRange"/>.
    /// </summary>
    public string? Tbs { get; init; }
}

/// <summary>Google recency filters available through Serper (<c>tbs=qdr:…</c>).</summary>
public enum SerperTimeRange
{
    /// <summary>The past hour (<c>qdr:h</c>).</summary>
    Hour,

    /// <summary>The past 24 hours (<c>qdr:d</c>).</summary>
    Day,

    /// <summary>The past week (<c>qdr:w</c>).</summary>
    Week,

    /// <summary>The past month (<c>qdr:m</c>).</summary>
    Month,

    /// <summary>The past year (<c>qdr:y</c>).</summary>
    Year,
}
