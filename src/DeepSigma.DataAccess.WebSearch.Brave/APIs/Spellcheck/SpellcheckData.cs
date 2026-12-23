using DeepSigma.DataAccess.Web;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Brave.Internal;

namespace DeepSigma.DataAccess.WebSearch.Brave;

/// <summary>Brave spellcheck (<c>GET /spellcheck/search</c>). Needs a Spellcheck plan.</summary>
public sealed class SpellcheckData : AbstractDataAPI
{
    /// <summary>The longest query Brave's spellcheck accepts (400 characters, at most 50 words).</summary>
    public const int MaxQueryLength = 400;

    internal SpellcheckData(BraveApiUtilities utilities, BraveOptions options) : base(utilities, options)
    {
    }

    /// <summary>Gets spelling corrections for a query.</summary>
    /// <param name="query">The query to check (1–400 characters).</param>
    /// <param name="parameters">Optional parameters; <see langword="null"/> uses Brave's defaults.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The corrected queries; empty when nothing needed correcting.</returns>
    /// <exception cref="ArgumentException"><paramref name="query"/> is blank or too long.</exception>
    /// <exception cref="WebSearchException">The request failed.</exception>
    public Task<BraveSpellcheckResponse> GetSpellcheck(string query, BraveSpellcheckParameters? parameters = null, CancellationToken cancellationToken = default)
    {
        RequireQuery(query, MaxQueryLength);
        return Utilities.GetAPIData(BuildUrl(query, parameters), GetSpellcheckFromJson, cancellationToken);
    }

    /// <summary>Parses a raw spellcheck response.</summary>
    /// <param name="json">The response body.</param>
    /// <returns>The parsed response, or <see langword="null"/> for a JSON <c>null</c>.</returns>
    /// <exception cref="System.Text.Json.JsonException">The JSON does not match the response shape.</exception>
    public static BraveSpellcheckResponse? GetSpellcheckFromJson(string json) =>
        Serializer.LoadFromJson<BraveSpellcheckResponse>(json, BraveJson.Options);

    internal static string BuildUrl(string query, BraveSpellcheckParameters? p) =>
        Url("spellcheck/search", query)
            .Add("country", p?.Country)
            .Add("lang", p?.Language)
            .Build();
}
