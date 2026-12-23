using DeepSigma.DataAccess.Web;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Tavily.Internal;

namespace DeepSigma.DataAccess.WebSearch.Tavily;

/// <summary>
/// The Tavily Crawl API (<c>POST /crawl</c>): traverses a site from a root URL and returns each page's content.
/// Costs the Map cost plus the Extract cost (e.g. 10 pages at basic depth ≈ 3 credits). Limited to 100 requests per minute.
/// </summary>
public sealed class CrawlData : AbstractDataAPI
{
    /// <summary>The endpoint path.</summary>
    public const string Endpoint = "crawl";

    internal CrawlData(TavilyUtilities utilities) : base(utilities)
    {
    }

    /// <summary>Crawls a site.</summary>
    /// <param name="request">The crawl request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <remarks>A crawl can run up to its server-side timeout (150 s by default); raise <see cref="TavilyOptions.Timeout"/> to match.</remarks>
    /// <exception cref="ArgumentNullException"><paramref name="request"/> is null.</exception>
    /// <exception cref="WebSearchException">The request failed (e.g. <see cref="InvalidSearchRequestException"/> when the URL is not supported).</exception>
    public Task<TavilyCrawlResponse?> GetCrawl(TavilyCrawlRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return Utilities.PostAPIData(Endpoint, SiteBody.From(request), TavilyJsonContext.Default.SiteBody, GetCrawlFromJson, cancellationToken);
    }

    /// <summary>Parses a Crawl response. Throws on a Tavily error body.</summary>
    /// <param name="json">The raw JSON.</param>
    /// <exception cref="System.Text.Json.JsonException">The JSON is malformed or does not match the model.</exception>
    /// <exception cref="WebSearchException">The JSON is a Tavily error.</exception>
    public static TavilyCrawlResponse? GetCrawlFromJson(string json) =>
        Serializer.LoadFromJson<TavilyCrawlResponse>(json, TavilyJsonContext.JsonOptions, TavilyResponseGuard.Guard);
}
