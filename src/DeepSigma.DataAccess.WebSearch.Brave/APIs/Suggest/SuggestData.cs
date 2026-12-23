using DeepSigma.DataAccess.Web;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Brave.Internal;

namespace DeepSigma.DataAccess.WebSearch.Brave;

/// <summary>Brave autosuggest (<c>GET /suggest/search</c>). Needs an Autosuggest plan.</summary>
public sealed class SuggestData : AbstractDataAPI
{
    /// <summary>The longest query Brave's autosuggest accepts (400 characters, at most 50 words).</summary>
    public const int MaxQueryLength = 400;

    internal SuggestData(BraveApiUtilities utilities, BraveOptions options) : base(utilities, options)
    {
    }

    /// <summary>Gets query completions for a partial query.</summary>
    /// <param name="query">The partial query (1–400 characters).</param>
    /// <param name="parameters">Optional parameters; <see langword="null"/> uses Brave's defaults.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The suggestions.</returns>
    /// <exception cref="ArgumentException"><paramref name="query"/> is blank or too long.</exception>
    /// <exception cref="WebSearchException">The request failed.</exception>
    public Task<BraveSuggestResponse> GetSuggestions(string query, BraveSuggestParameters? parameters = null, CancellationToken cancellationToken = default)
    {
        RequireQuery(query, MaxQueryLength);
        return Utilities.GetAPIData(BuildUrl(query, parameters), GetSuggestionsFromJson, cancellationToken);
    }

    /// <summary>Parses a raw autosuggest response.</summary>
    /// <param name="json">The response body.</param>
    /// <returns>The parsed response, or <see langword="null"/> for a JSON <c>null</c>.</returns>
    /// <exception cref="System.Text.Json.JsonException">The JSON does not match the response shape.</exception>
    public static BraveSuggestResponse? GetSuggestionsFromJson(string json) =>
        Serializer.LoadFromJson<BraveSuggestResponse>(json, BraveJson.Options);

    internal static string BuildUrl(string query, BraveSuggestParameters? p) =>
        Url("suggest/search", query)
            .Add("country", p?.Country)
            .Add("lang", p?.Language)
            .Add("count", p?.Count)
            .Add("rich", p?.Rich)
            .Build();
}
