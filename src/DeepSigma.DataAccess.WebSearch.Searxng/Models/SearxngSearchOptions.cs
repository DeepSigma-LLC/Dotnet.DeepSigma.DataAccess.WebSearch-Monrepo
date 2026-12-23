using DeepSigma.DataAccess.WebSearch.Abstraction;

namespace DeepSigma.DataAccess.WebSearch.Searxng;

/// <summary>
/// Search options for SearXNG: the shared <see cref="WebSearchOptions"/> plus SearXNG-only settings.
/// </summary>
/// <remarks>
/// How the shared options map to SearXNG:
/// <list type="bullet">
///   <item><see cref="WebSearchOptions.Page"/> → <c>pageno</c>.</item>
///   <item><see cref="WebSearchOptions.Language"/> and <see cref="WebSearchOptions.Country"/> → <c>language</c>
///     (<c>en</c>, or <c>en-US</c> when both are set).</item>
///   <item><see cref="WebSearchOptions.SafeSearch"/> → <c>safesearch</c> (0/1/2).</item>
///   <item><see cref="WebSearchOptions.TimeRange"/> → <c>time_range</c> (day/week/month/year).</item>
///   <item><see cref="WebSearchOptions.ResultsPerPage"/> is <b>not supported</b>: the page size is fixed by the instance.</item>
/// </list>
/// </remarks>
public sealed record SearxngSearchOptions : WebSearchOptions
{
    /// <summary>
    /// SearXNG categories to search, e.g. <c>general</c>, <c>news</c>, <c>images</c>.
    /// <see langword="null"/> or empty uses the instance default.
    /// </summary>
    public IReadOnlyList<string>? Categories { get; init; }

    /// <summary>
    /// Restrict the search to these engines, e.g. <c>bing</c>, <c>duckduckgo</c>.
    /// <see langword="null"/> or empty uses the engines enabled on the instance.
    /// </summary>
    public IReadOnlyList<string>? Engines { get; init; }
}
