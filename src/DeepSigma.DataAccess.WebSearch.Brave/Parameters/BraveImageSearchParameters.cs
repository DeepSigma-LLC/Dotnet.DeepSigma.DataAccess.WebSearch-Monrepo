using DeepSigma.DataAccess.WebSearch.Abstraction;
using static DeepSigma.DataAccess.WebSearch.Brave.BraveParameterChecks;

namespace DeepSigma.DataAccess.WebSearch.Brave;

/// <summary>
/// Optional parameters for an image search (<c>GET /images/search</c>). Unset values use Brave's defaults.
/// Image search is not paginated: there is no offset.
/// </summary>
public sealed record BraveImageSearchParameters
{
    /// <summary>The largest <see cref="Count"/> Brave accepts for image search.</summary>
    public const int MaxCount = 200;

    /// <summary>Results to return, 1–200 (<c>count</c>). Brave's default is 50.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is outside 1–200.</exception>
    public int? Count { get; init => field = Range(value, 1, MaxCount, nameof(Count)); }

    /// <summary>The 2-letter country code, or <c>ALL</c> (<c>country</c>).</summary>
    public string? Country { get; init; }

    /// <summary>The language of the results, e.g. <c>en</c> (<c>search_lang</c>).</summary>
    public string? SearchLanguage { get; init; }

    /// <summary>
    /// Adult content filtering (<c>safesearch</c>). Image search only supports off and strict, so
    /// <see cref="Abstraction.SafeSearch.Moderate"/> is sent as strict. Brave's default is strict.
    /// </summary>
    public SafeSearch? SafeSearch { get; init; }

    /// <summary>Whether Brave may spell-correct the query (<c>spellcheck</c>).</summary>
    public bool? Spellcheck { get; init; }
}
