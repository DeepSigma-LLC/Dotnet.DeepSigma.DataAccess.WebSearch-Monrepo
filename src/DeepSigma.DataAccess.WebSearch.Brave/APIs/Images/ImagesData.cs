using DeepSigma.DataAccess.Web;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Brave.Internal;

namespace DeepSigma.DataAccess.WebSearch.Brave;

/// <summary>Brave image search (<c>GET /images/search</c>).</summary>
public sealed class ImagesData : AbstractDataAPI
{
    /// <summary>The longest query Brave's image search accepts (400 characters, at most 50 words).</summary>
    public const int MaxQueryLength = 400;

    internal ImagesData(BraveApiUtilities utilities, BraveOptions options) : base(utilities, options)
    {
    }

    /// <summary>Searches images. Image search is not paginated.</summary>
    /// <param name="query">The search terms (1–400 characters, at most 50 words).</param>
    /// <param name="parameters">Optional parameters; <see langword="null"/> uses Brave's defaults.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The image results.</returns>
    /// <exception cref="ArgumentException"><paramref name="query"/> is blank or too long.</exception>
    /// <exception cref="WebSearchException">The request failed.</exception>
    public Task<BraveImageSearchResponse> GetImageSearch(string query, BraveImageSearchParameters? parameters = null, CancellationToken cancellationToken = default)
    {
        RequireQuery(query, MaxQueryLength);
        return Utilities.GetAPIData(BuildUrl(query, parameters), GetImageSearchFromJson, cancellationToken);
    }

    /// <summary>Parses a raw image search response.</summary>
    /// <param name="json">The response body.</param>
    /// <returns>The parsed response, or <see langword="null"/> for a JSON <c>null</c>.</returns>
    /// <exception cref="System.Text.Json.JsonException">The JSON does not match the response shape.</exception>
    public static BraveImageSearchResponse? GetImageSearchFromJson(string json) =>
        Serializer.LoadFromJson<BraveImageSearchResponse>(json, BraveJson.Options);

    internal static string BuildUrl(string query, BraveImageSearchParameters? p) =>
        Url("images/search", query)
            .Add("country", p?.Country)
            .Add("search_lang", p?.SearchLanguage)
            .Add("count", p?.Count)
            .Add("safesearch", p?.SafeSearch?.BraveImageCode)
            .Add("spellcheck", p?.Spellcheck)
            .Build();
}
