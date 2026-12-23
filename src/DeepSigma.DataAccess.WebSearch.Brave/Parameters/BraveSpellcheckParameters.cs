namespace DeepSigma.DataAccess.WebSearch.Brave;

/// <summary>Optional parameters for spellcheck (<c>GET /spellcheck/search</c>). Unset values use Brave's defaults.</summary>
public sealed record BraveSpellcheckParameters
{
    /// <summary>The 2-letter country code (<c>country</c>).</summary>
    public string? Country { get; init; }

    /// <summary>The language of the query, e.g. <c>en</c> (<c>lang</c>).</summary>
    public string? Language { get; init; }
}
