using DeepSigma.DataAccess.Web;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Brave.Internal;

namespace DeepSigma.DataAccess.WebSearch.Brave;

/// <summary>Brave web search (<c>GET /web/search</c>).</summary>
public sealed class WebData : AbstractDataAPI
{
    /// <summary>The longest query Brave's web search accepts (600 characters, at most 75 words).</summary>
    public const int MaxQueryLength = 600;

    internal WebData(BraveApiUtilities utilities, BraveOptions options) : base(utilities, options)
    {
    }

    /// <summary>Searches the web.</summary>
    /// <param name="query">The search terms (1–600 characters, at most 75 words). Search operators are supported.</param>
    /// <param name="parameters">Optional parameters; <see langword="null"/> uses Brave's defaults.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The full response: web results plus any news, videos, discussions, FAQ, infobox and locations.</returns>
    /// <exception cref="ArgumentException"><paramref name="query"/> is blank or too long.</exception>
    /// <exception cref="WebSearchException">The request failed; see <see cref="BraveSearchAPI"/> for which subtype means what.</exception>
    public Task<BraveWebSearchResponse> GetWebSearch(string query, BraveWebSearchParameters? parameters = null, CancellationToken cancellationToken = default)
    {
        RequireQuery(query, MaxQueryLength);
        return Utilities.GetAPIData(BuildUrl(query, parameters), GetWebSearchFromJson, cancellationToken);
    }

    /// <summary>Parses a raw web search response.</summary>
    /// <param name="json">The response body.</param>
    /// <returns>The parsed response, or <see langword="null"/> for a JSON <c>null</c>.</returns>
    /// <exception cref="System.Text.Json.JsonException">The JSON does not match the response shape.</exception>
    public static BraveWebSearchResponse? GetWebSearchFromJson(string json) =>
        Serializer.LoadFromJson<BraveWebSearchResponse>(json, BraveJson.Options);

    internal static string BuildUrl(string query, BraveWebSearchParameters? p) =>
        Url("web/search", query)
            .Add("country", p?.Country)
            .Add("search_lang", p?.SearchLanguage)
            .Add("ui_lang", p?.UiLanguage)
            .Add("count", p?.Count)
            .Add("offset", p?.Offset)
            .Add("safesearch", p?.SafeSearch?.BraveCode)
            .Add("freshness", p?.Freshness?.WireCode)
            .Add("text_decorations", p?.TextDecorations)
            .Add("spellcheck", p?.Spellcheck)
            .Add("result_filter", p?.ResultFilter?.BraveCode)
            .AddEach("goggles", p?.Goggles)
            .Add("units", p?.Units?.BraveCode)
            .Add("extra_snippets", p?.ExtraSnippets)
            .Build();
}
