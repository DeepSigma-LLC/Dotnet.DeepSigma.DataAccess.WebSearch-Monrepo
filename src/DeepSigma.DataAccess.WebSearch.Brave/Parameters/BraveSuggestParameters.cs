using static DeepSigma.DataAccess.WebSearch.Brave.BraveParameterChecks;

namespace DeepSigma.DataAccess.WebSearch.Brave;

/// <summary>Optional parameters for autosuggest (<c>GET /suggest/search</c>). Unset values use Brave's defaults.</summary>
public sealed record BraveSuggestParameters
{
    /// <summary>The largest <see cref="Count"/> Brave accepts for autosuggest.</summary>
    public const int MaxCount = 20;

    /// <summary>Suggestions to return, 1–20 (<c>count</c>). Brave's default is 5.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is outside 1–20.</exception>
    public int? Count { get; init => field = Range(value, 1, MaxCount, nameof(Count)); }

    /// <summary>The 2-letter country code (<c>country</c>).</summary>
    public string? Country { get; init; }

    /// <summary>The language of the suggestions, e.g. <c>en</c> (<c>lang</c>).</summary>
    public string? Language { get; init; }

    /// <summary>
    /// Whether to return rich suggestions with entity titles, descriptions and images (<c>rich</c>).
    /// Needs a plan that includes it; otherwise Brave answers <c>OPTION_NOT_IN_PLAN</c>.
    /// </summary>
    public bool? Rich { get; init; }
}
