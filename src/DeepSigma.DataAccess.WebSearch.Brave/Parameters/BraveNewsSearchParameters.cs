using DeepSigma.DataAccess.WebSearch.Abstraction;
using static DeepSigma.DataAccess.WebSearch.Brave.BraveParameterChecks;

namespace DeepSigma.DataAccess.WebSearch.Brave;

/// <summary>Optional parameters for a news search (<c>GET /news/search</c>). Unset values use Brave's defaults.</summary>
public sealed record BraveNewsSearchParameters
{
    /// <summary>The largest <see cref="Count"/> Brave accepts for news search.</summary>
    public const int MaxCount = 50;

    /// <summary>Results per page, 1–50 (<c>count</c>). Brave's default is 20.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is outside 1–50.</exception>
    public int? Count { get; init => field = Range(value, 1, MaxCount, nameof(Count)); }

    /// <summary>The 0-based page to return, 0–9 (<c>offset</c>).</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is outside 0–9.</exception>
    public int? Offset { get; init => field = Range(value, 0, BraveWebSearchParameters.MaxOffset, nameof(Offset)); }

    /// <summary>The 2-letter country code, or <c>ALL</c> (<c>country</c>).</summary>
    public string? Country { get; init; }

    /// <summary>The language of the results, e.g. <c>en</c> (<c>search_lang</c>).</summary>
    public string? SearchLanguage { get; init; }

    /// <summary>The language of the response's UI strings, e.g. <c>en-US</c> (<c>ui_lang</c>).</summary>
    public string? UiLanguage { get; init; }

    /// <summary>Adult content filtering (<c>safesearch</c>). Brave's default for news is strict.</summary>
    public SafeSearch? SafeSearch { get; init; }

    /// <summary>Only return articles discovered within this period (<c>freshness</c>).</summary>
    public BraveFreshness? Freshness { get; init; }

    /// <summary>Whether Brave may spell-correct the query (<c>spellcheck</c>).</summary>
    public bool? Spellcheck { get; init; }

    /// <summary>Whether to return up to 5 extra snippets per result (<c>extra_snippets</c>). Plan-dependent.</summary>
    public bool? ExtraSnippets { get; init; }

    /// <summary>Up to 3 Goggles that re-rank results (<c>goggles</c>).</summary>
    public IReadOnlyList<string>? Goggles { get; init; }
}
