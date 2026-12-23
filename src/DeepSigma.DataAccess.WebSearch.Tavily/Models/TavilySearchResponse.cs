using System.Text.Json;
using System.Text.Json.Serialization;
using DeepSigma.DataAccess.WebSearch.Tavily.Converters;

namespace DeepSigma.DataAccess.WebSearch.Tavily;

/// <summary>A Tavily Search response (<c>POST /search</c>).</summary>
public sealed class TavilySearchResponse : TavilyResponseBase
{
    /// <summary>The query that was run (<c>query</c>).</summary>
    [JsonPropertyName("query")]
    public string? Query { get; set; }

    /// <summary>The LLM-generated answer (<c>answer</c>), when <see cref="TavilySearchRequest.IncludeAnswer"/> was set.</summary>
    [JsonPropertyName("answer")]
    public string? Answer { get; set; }

    /// <summary>Query-related images (<c>images</c>), when <see cref="TavilySearchRequest.IncludeImages"/> was set.</summary>
    [JsonPropertyName("images")]
    [JsonConverter(typeof(TavilyImageListConverter))]
    public List<TavilyImage> Images { get; set; } = [];

    /// <summary>The results, most relevant first (<c>results</c>). Empty when nothing was found.</summary>
    [JsonPropertyName("results")]
    public List<TavilySearchResult> Results { get; set; } = [];

    /// <summary>The topic and depth Tavily chose (<c>auto_parameters</c>), when <see cref="TavilySearchRequest.AutoParameters"/> was set.</summary>
    [JsonPropertyName("auto_parameters")]
    public Dictionary<string, JsonElement>? AutoParameters { get; set; }
}

/// <summary>One Tavily search result.</summary>
public sealed class TavilySearchResult
{
    /// <summary>The page title (<c>title</c>).</summary>
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    /// <summary>The page URL (<c>url</c>).</summary>
    [JsonPropertyName("url")]
    public string? Url { get; set; }

    /// <summary>The most query-relevant content from the page (<c>content</c>).</summary>
    [JsonPropertyName("content")]
    public string? Content { get; set; }

    /// <summary>Tavily's relevance score, higher is more relevant (<c>score</c>).</summary>
    [JsonPropertyName("score")]
    public double? Score { get; set; }

    /// <summary>The cleaned page content (<c>raw_content</c>), when <see cref="TavilySearchRequest.IncludeRawContent"/> was set.</summary>
    [JsonPropertyName("raw_content")]
    public string? RawContent { get; set; }

    /// <summary>
    /// Tavily's best estimate of when the page was published or last updated (<c>published_date</c>), as sent, e.g.
    /// <c>Tue, 11 Mar 2025 17:00:00 GMT</c>. Present for the news topic or with <c>include_published_date</c>.
    /// </summary>
    [JsonPropertyName("published_date")]
    public string? PublishedDate { get; set; }

    /// <summary>The site's favicon URL (<c>favicon</c>), when <see cref="TavilySearchRequest.IncludeFavicon"/> was set.</summary>
    [JsonPropertyName("favicon")]
    public string? Favicon { get; set; }

    /// <summary>Images from the page (<c>images</c>), when <see cref="TavilySearchRequest.IncludeImages"/> was set.</summary>
    [JsonPropertyName("images")]
    [JsonConverter(typeof(TavilyImageListConverter))]
    public List<TavilyImage> Images { get; set; } = [];

    /// <summary>The result's id (<c>id</c>).</summary>
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    /// <summary>Fields this package does not model yet, keyed by their wire name.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; set; }
}
