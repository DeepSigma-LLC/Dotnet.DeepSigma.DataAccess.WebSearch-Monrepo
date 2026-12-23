using DeepSigma.DataAccess.Web;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Brave.Internal;

namespace DeepSigma.DataAccess.WebSearch.Brave;

/// <summary>Brave video search (<c>GET /videos/search</c>).</summary>
public sealed class VideosData : AbstractDataAPI
{
    /// <summary>The longest query Brave's video search accepts (400 characters, at most 50 words).</summary>
    public const int MaxQueryLength = 400;

    internal VideosData(BraveApiUtilities utilities, BraveOptions options) : base(utilities, options)
    {
    }

    /// <summary>Searches videos.</summary>
    /// <param name="query">The search terms (1–400 characters, at most 50 words).</param>
    /// <param name="parameters">Optional parameters; <see langword="null"/> uses Brave's defaults.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The video results.</returns>
    /// <exception cref="ArgumentException"><paramref name="query"/> is blank or too long.</exception>
    /// <exception cref="WebSearchException">The request failed.</exception>
    public Task<BraveVideoSearchResponse> GetVideoSearch(string query, BraveVideoSearchParameters? parameters = null, CancellationToken cancellationToken = default)
    {
        RequireQuery(query, MaxQueryLength);
        return Utilities.GetAPIData(BuildUrl(query, parameters), GetVideoSearchFromJson, cancellationToken);
    }

    /// <summary>Parses a raw video search response.</summary>
    /// <param name="json">The response body.</param>
    /// <returns>The parsed response, or <see langword="null"/> for a JSON <c>null</c>.</returns>
    /// <exception cref="System.Text.Json.JsonException">The JSON does not match the response shape.</exception>
    public static BraveVideoSearchResponse? GetVideoSearchFromJson(string json) =>
        Serializer.LoadFromJson<BraveVideoSearchResponse>(json, BraveJson.Options);

    internal static string BuildUrl(string query, BraveVideoSearchParameters? p) =>
        Url("videos/search", query)
            .Add("country", p?.Country)
            .Add("search_lang", p?.SearchLanguage)
            .Add("ui_lang", p?.UiLanguage)
            .Add("count", p?.Count)
            .Add("offset", p?.Offset)
            .Add("safesearch", p?.SafeSearch?.BraveCode)
            .Add("freshness", p?.Freshness?.WireCode)
            .Add("spellcheck", p?.Spellcheck)
            .Build();
}
