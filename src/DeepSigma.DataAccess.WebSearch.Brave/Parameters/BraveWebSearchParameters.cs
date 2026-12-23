using DeepSigma.DataAccess.WebSearch.Abstraction;
using static DeepSigma.DataAccess.WebSearch.Brave.BraveParameterChecks;

namespace DeepSigma.DataAccess.WebSearch.Brave;

/// <summary>
/// Optional parameters for a web search (<c>GET /web/search</c>). Unset values use Brave's defaults.
/// </summary>
public sealed record BraveWebSearchParameters
{
    /// <summary>The largest <see cref="Count"/> Brave accepts for web search.</summary>
    public const int MaxCount = 20;

    /// <summary>The largest <see cref="Offset"/> Brave accepts.</summary>
    public const int MaxOffset = 9;

    /// <summary>Web results per page, 1–20 (<c>count</c>). Brave's default is 20.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is outside 1–20.</exception>
    public int? Count { get; init => field = Range(value, 1, MaxCount, nameof(Count)); }

    /// <summary>
    /// The 0-based page to return, 0–9 (<c>offset</c>). It counts pages of <see cref="Count"/> results, not results.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is outside 0–9.</exception>
    public int? Offset { get; init => field = Range(value, 0, MaxOffset, nameof(Offset)); }

    /// <summary>The 2-letter country code to get results for, e.g. <c>US</c>, or <c>ALL</c> (<c>country</c>).</summary>
    public string? Country { get; init; }

    /// <summary>The language of the results, e.g. <c>en</c>, <c>pt-br</c>, <c>zh-hans</c> (<c>search_lang</c>).</summary>
    public string? SearchLanguage { get; init; }

    /// <summary>The language of the response's UI strings, e.g. <c>en-US</c> (<c>ui_lang</c>).</summary>
    public string? UiLanguage { get; init; }

    /// <summary>Adult content filtering (<c>safesearch</c>). Brave's default is moderate.</summary>
    public SafeSearch? SafeSearch { get; init; }

    /// <summary>Only return pages discovered within this period (<c>freshness</c>).</summary>
    public BraveFreshness? Freshness { get; init; }

    /// <summary>Whether Brave may spell-correct the query (<c>spellcheck</c>). Brave's default is on.</summary>
    public bool? Spellcheck { get; init; }

    /// <summary>Whether snippets contain highlight markup (<c>text_decorations</c>). Brave's default is on.</summary>
    public bool? TextDecorations { get; init; }

    /// <summary>Which response sections to include (<c>result_filter</c>).</summary>
    public BraveResultFilter? ResultFilter { get; init; }

    /// <summary>The measurement system for results (<c>units</c>).</summary>
    public BraveUnits? Units { get; init; }

    /// <summary>
    /// Up to 3 Goggles (URLs or inline definitions) that re-rank results (<c>goggles</c>). Ignored by Brave when your
    /// plan does not include Goggles.
    /// </summary>
    public IReadOnlyList<string>? Goggles { get; init; }

    /// <summary>Whether to return up to 5 extra snippets per result (<c>extra_snippets</c>). Plan-dependent.</summary>
    public bool? ExtraSnippets { get; init; }
}
