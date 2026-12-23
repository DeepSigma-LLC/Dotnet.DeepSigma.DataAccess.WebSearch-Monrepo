using DeepSigma.DataAccess.Web;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Tavily.Internal;

namespace DeepSigma.DataAccess.WebSearch.Tavily;

/// <summary>
/// The Tavily Map API (<c>POST /map</c>): discovers a site's URLs without extracting content. Costs 1 credit per
/// 10 successful pages (2 with instructions). Limited to 100 requests per minute.
/// </summary>
public sealed class MapData : AbstractDataAPI
{
    /// <summary>The endpoint path.</summary>
    public const string Endpoint = "map";

    internal MapData(TavilyUtilities utilities) : base(utilities)
    {
    }

    /// <summary>Maps a site.</summary>
    /// <param name="request">The map request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ArgumentNullException"><paramref name="request"/> is null.</exception>
    /// <exception cref="WebSearchException">The request failed (e.g. <see cref="InvalidSearchRequestException"/> when the URL is not supported).</exception>
    public Task<TavilyMapResponse?> GetMap(TavilyMapRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return Utilities.PostAPIData(Endpoint, SiteBody.From(request), TavilyJsonContext.Default.SiteBody, GetMapFromJson, cancellationToken);
    }

    /// <summary>Parses a Map response. Throws on a Tavily error body.</summary>
    /// <param name="json">The raw JSON.</param>
    /// <exception cref="System.Text.Json.JsonException">The JSON is malformed or does not match the model.</exception>
    /// <exception cref="WebSearchException">The JSON is a Tavily error.</exception>
    public static TavilyMapResponse? GetMapFromJson(string json) =>
        Serializer.LoadFromJson<TavilyMapResponse>(json, TavilyJsonContext.JsonOptions, TavilyResponseGuard.Guard);
}
