using DeepSigma.DataAccess.Web;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Tavily.Internal;

namespace DeepSigma.DataAccess.WebSearch.Tavily;

/// <summary>
/// The Tavily Extract API (<c>POST /extract</c>): cleaned content (Markdown or text) of up to 20 URLs per request.
/// Costs 1 credit per 5 successful URLs at basic depth, 2 at advanced; failed URLs are free.
/// </summary>
public sealed class ExtractData : AbstractDataAPI
{
    /// <summary>The endpoint path.</summary>
    public const string Endpoint = "extract";

    internal ExtractData(TavilyUtilities utilities) : base(utilities)
    {
    }

    /// <summary>Extracts <paramref name="urls"/> with Tavily's defaults (basic depth, Markdown).</summary>
    /// <param name="urls">1–20 URLs.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ArgumentException">No URLs, more than 20, or a blank URL.</exception>
    /// <exception cref="WebSearchException">The request failed.</exception>
    public Task<TavilyExtractResponse?> GetExtract(IEnumerable<string> urls, CancellationToken cancellationToken = default) =>
        GetExtract(new TavilyExtractRequest(urls), cancellationToken);

    /// <summary>Extracts page content with every Tavily option available.</summary>
    /// <param name="request">The extract request.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The response; URLs that failed are in <see cref="TavilyExtractResponse.FailedResults"/>, not thrown.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="request"/> is null.</exception>
    /// <exception cref="WebSearchException">The request failed as a whole (e.g. every URL was invalid).</exception>
    public Task<TavilyExtractResponse?> GetExtract(TavilyExtractRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return Utilities.PostAPIData(Endpoint, ExtractBody.From(request), TavilyJsonContext.Default.ExtractBody, GetExtractFromJson, cancellationToken);
    }

    /// <summary>Parses an Extract response. Throws on a Tavily error body.</summary>
    /// <param name="json">The raw JSON.</param>
    /// <exception cref="System.Text.Json.JsonException">The JSON is malformed or does not match the model.</exception>
    /// <exception cref="WebSearchException">The JSON is a Tavily error.</exception>
    public static TavilyExtractResponse? GetExtractFromJson(string json) =>
        Serializer.LoadFromJson<TavilyExtractResponse>(json, TavilyJsonContext.JsonOptions, TavilyResponseGuard.Guard);
}
