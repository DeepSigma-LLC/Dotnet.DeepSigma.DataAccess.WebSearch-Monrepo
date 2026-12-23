using DeepSigma.DataAccess.WebSearch.Abstraction;

namespace DeepSigma.DataAccess.WebSearch.Brave;

/// <summary>
/// Search options for <see cref="BraveSearchProvider"/>: the shared <see cref="WebSearchOptions"/> plus Brave-only settings.
/// </summary>
/// <remarks>
/// How the shared options map to Brave web search:
/// <list type="bullet">
///   <item><see cref="WebSearchOptions.Page"/> → <c>offset</c> (<c>Page - 1</c>). Brave serves at most 10 pages
///     (offset 0–9), so pages after 10 return no hits without calling Brave.</item>
///   <item><see cref="WebSearchOptions.ResultsPerPage"/> → <c>count</c>, clamped to Brave's maximum of 20.</item>
///   <item><see cref="WebSearchOptions.Language"/> → <c>search_lang</c>. <c>pt</c> becomes <c>pt-br</c> (country BR)
///     or <c>pt-pt</c>; <c>zh</c> becomes <c>zh-hant</c> (country TW/HK) or <c>zh-hans</c>; <c>no</c>/<c>nn</c> become <c>nb</c>.</item>
///   <item><see cref="WebSearchOptions.Country"/> → <c>country</c> (upper-cased; <c>UK</c> becomes <c>GB</c>).</item>
///   <item><see cref="WebSearchOptions.SafeSearch"/> → <c>safesearch</c> (off/moderate/strict).</item>
///   <item><see cref="WebSearchOptions.TimeRange"/> → <c>freshness</c> (pd/pw/pm/py), unless <see cref="Freshness"/> is set.</item>
/// </list>
/// The provider sends <c>text_decorations=false</c> by default so snippets are plain text.
/// </remarks>
public sealed record BraveSearchOptions : WebSearchOptions
{
    /// <summary>
    /// A recency filter that overrides <see cref="WebSearchOptions.TimeRange"/>, e.g. a custom date range
    /// from <see cref="BraveFreshness.Between(DateOnly, DateOnly)"/>.
    /// </summary>
    public BraveFreshness? Freshness { get; init; }

    /// <summary>Which response sections Brave computes (<c>result_filter</c>). The provider only returns web results.</summary>
    public BraveResultFilter? ResultFilter { get; init; }

    /// <summary>
    /// Whether to request up to 5 extra snippets per result (<c>extra_snippets</c>). They are put in
    /// <see cref="SearchHit.AdditionalData"/> under <c>extra_snippets</c>. Plan-dependent.
    /// </summary>
    public bool? ExtraSnippets { get; init; }

    /// <summary>Whether Brave may spell-correct the query (<c>spellcheck</c>). Brave's default is on.</summary>
    public bool? Spellcheck { get; init; }

    /// <summary>Whether snippets keep Brave's highlight markup (<c>text_decorations</c>). Defaults to off here.</summary>
    public bool? TextDecorations { get; init; }

    /// <summary>Up to 3 Goggles (URLs or inline definitions) that re-rank results (<c>goggles</c>).</summary>
    public IReadOnlyList<string>? Goggles { get; init; }

    /// <summary>The measurement system for results (<c>units</c>).</summary>
    public BraveUnits? Units { get; init; }

    /// <summary>The language of the response's UI strings, e.g. <c>en-US</c> (<c>ui_lang</c>).</summary>
    public string? UiLanguage { get; init; }
}
