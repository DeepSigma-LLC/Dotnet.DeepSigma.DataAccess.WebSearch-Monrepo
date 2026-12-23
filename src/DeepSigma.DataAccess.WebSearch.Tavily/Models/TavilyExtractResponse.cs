using System.Text.Json.Serialization;
using DeepSigma.DataAccess.WebSearch.Tavily.Converters;

namespace DeepSigma.DataAccess.WebSearch.Tavily;

/// <summary>A Tavily Extract response (<c>POST /extract</c>).</summary>
/// <remarks>
/// Extract answers HTTP 200 even when some (or all) URLs fail: check <see cref="FailedResults"/> as well as
/// <see cref="Results"/>.
/// </remarks>
public sealed class TavilyExtractResponse : TavilyResponseBase
{
    /// <summary>The URLs extracted successfully (<c>results</c>).</summary>
    [JsonPropertyName("results")]
    public List<TavilyExtractResult> Results { get; set; } = [];

    /// <summary>The URLs that could not be extracted, with the reason (<c>failed_results</c>). Not charged.</summary>
    [JsonPropertyName("failed_results")]
    public List<TavilyFailedResult> FailedResults { get; set; } = [];
}

/// <summary>The content of one page, from Extract or Crawl.</summary>
public sealed class TavilyExtractResult
{
    /// <summary>The page URL (<c>url</c>).</summary>
    [JsonPropertyName("url")]
    public string? Url { get; set; }

    /// <summary>
    /// The page content in the requested format (<c>raw_content</c>). With a query or instructions, the most relevant
    /// chunks joined by <c>[...]</c>.
    /// </summary>
    [JsonPropertyName("raw_content")]
    public string? RawContent { get; set; }

    /// <summary>Images found on the page (<c>images</c>), when requested.</summary>
    [JsonPropertyName("images")]
    [JsonConverter(typeof(TavilyImageListConverter))]
    public List<TavilyImage> Images { get; set; } = [];

    /// <summary>The site's favicon URL (<c>favicon</c>), when requested.</summary>
    [JsonPropertyName("favicon")]
    public string? Favicon { get; set; }

    /// <summary>The page's published date as sent (<c>published_date</c>), when requested (Extract only).</summary>
    [JsonPropertyName("published_date")]
    public string? PublishedDate { get; set; }
}

/// <summary>A URL Extract could not process.</summary>
public sealed class TavilyFailedResult
{
    /// <summary>The URL (<c>url</c>).</summary>
    [JsonPropertyName("url")]
    public string? Url { get; set; }

    /// <summary>Why it failed (<c>error</c>), e.g. <c>Failed to retrieve content</c>.</summary>
    [JsonPropertyName("error")]
    public string? Error { get; set; }
}

/// <summary>A Tavily Crawl response (<c>POST /crawl</c>).</summary>
public sealed class TavilyCrawlResponse : TavilyResponseBase
{
    /// <summary>The root URL that was crawled (<c>base_url</c>).</summary>
    [JsonPropertyName("base_url")]
    public string? BaseUrl { get; set; }

    /// <summary>Every crawled page with its content (<c>results</c>).</summary>
    [JsonPropertyName("results")]
    public List<TavilyExtractResult> Results { get; set; } = [];
}

/// <summary>A Tavily Map response (<c>POST /map</c>).</summary>
public sealed class TavilyMapResponse : TavilyResponseBase
{
    /// <summary>The root URL that was mapped (<c>base_url</c>).</summary>
    [JsonPropertyName("base_url")]
    public string? BaseUrl { get; set; }

    /// <summary>The URLs discovered (<c>results</c>).</summary>
    [JsonPropertyName("results")]
    public List<string> Results { get; set; } = [];
}
