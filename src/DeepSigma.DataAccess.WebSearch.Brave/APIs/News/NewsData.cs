using DeepSigma.DataAccess.Web;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Brave.Internal;

namespace DeepSigma.DataAccess.WebSearch.Brave;

/// <summary>Brave news search (<c>GET /news/search</c>).</summary>
public sealed class NewsData : AbstractDataAPI
{
    /// <summary>The longest query Brave's news search accepts (400 characters, at most 50 words).</summary>
    public const int MaxQueryLength = 400;

    internal NewsData(BraveApiUtilities utilities, BraveOptions options) : base(utilities, options)
    {
    }

    /// <summary>Searches news articles.</summary>
    /// <param name="query">The search terms (1–400 characters, at most 50 words).</param>
    /// <param name="parameters">Optional parameters; <see langword="null"/> uses Brave's defaults.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The news results.</returns>
    /// <exception cref="ArgumentException"><paramref name="query"/> is blank or too long.</exception>
    /// <exception cref="WebSearchException">The request failed.</exception>
    public Task<BraveNewsSearchResponse> GetNewsSearch(string query, BraveNewsSearchParameters? parameters = null, CancellationToken cancellationToken = default)
    {
        RequireQuery(query, MaxQueryLength);
        return Utilities.GetAPIData(BuildUrl(query, parameters), GetNewsSearchFromJson, cancellationToken);
    }

    /// <summary>Parses a raw news search response.</summary>
    /// <param name="json">The response body.</param>
    /// <returns>The parsed response, or <see langword="null"/> for a JSON <c>null</c>.</returns>
    /// <exception cref="System.Text.Json.JsonException">The JSON does not match the response shape.</exception>
    public static BraveNewsSearchResponse? GetNewsSearchFromJson(string json) =>
        Serializer.LoadFromJson<BraveNewsSearchResponse>(json, BraveJson.Options);

    internal static string BuildUrl(string query, BraveNewsSearchParameters? p) =>
        Url("news/search", query)
            .Add("country", p?.Country)
            .Add("search_lang", p?.SearchLanguage)
            .Add("ui_lang", p?.UiLanguage)
            .Add("count", p?.Count)
            .Add("offset", p?.Offset)
            .Add("safesearch", p?.SafeSearch?.BraveCode)
            .Add("freshness", p?.Freshness?.WireCode)
            .Add("spellcheck", p?.Spellcheck)
            .Add("extra_snippets", p?.ExtraSnippets)
            .AddEach("goggles", p?.Goggles)
            .Build();
}
