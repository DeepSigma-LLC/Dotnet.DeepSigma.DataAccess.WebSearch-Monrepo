using System.Net;

namespace DeepSigma.DataAccess.WebSearch.Abstraction;

/// <summary>
/// The raw result of fetching a web page with an <see cref="IPageFetcher"/>.
/// </summary>
/// <param name="Url">The URL that was requested.</param>
/// <param name="Html">The page's HTML (or other text content). Empty when the response had no body.</param>
/// <param name="StatusCode">The HTTP status code of the final response.</param>
/// <param name="FetchedAt">When the page was fetched (UTC).</param>
public sealed record FetchedPage(Uri Url, string Html, HttpStatusCode StatusCode, DateTimeOffset FetchedAt)
{
    /// <summary>The response's media type, e.g. <c>text/html</c>, when known.</summary>
    public string? ContentType { get; init; }

    /// <summary>
    /// The URL the content was finally served from, after redirects. <see langword="null"/> when
    /// it is the same as <see cref="Url"/> or unknown.
    /// </summary>
    public Uri? FinalUrl { get; init; }

    /// <summary>The URL the content actually came from: <see cref="FinalUrl"/> when known, otherwise <see cref="Url"/>.</summary>
    public Uri EffectiveUrl => FinalUrl ?? Url;
}
