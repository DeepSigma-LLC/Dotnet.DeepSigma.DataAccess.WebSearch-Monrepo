using System.Text.Json.Serialization;

namespace DeepSigma.DataAccess.WebSearch.Brave;

/// <summary>The response of a news search (<c>GET /news/search</c>).</summary>
public sealed record BraveNewsSearchResponse
{
    /// <summary>The response type: <c>news</c>.</summary>
    [JsonPropertyName("type")] public string? Type { get; init; }

    /// <summary>Information about the query Brave ran.</summary>
    [JsonPropertyName("query")] public BraveQuery? Query { get; init; }

    /// <summary>The news results in rank order.</summary>
    [JsonPropertyName("results")] public List<BraveNewsResult> Results { get; init; } = [];
}

/// <summary>The news section of a web search (Brave's <c>news</c>).</summary>
public sealed record BraveNewsResults
{
    /// <summary>The section type: <c>news</c>.</summary>
    [JsonPropertyName("type")] public string? Type { get; init; }

    /// <summary>The news results in rank order.</summary>
    [JsonPropertyName("results")] public List<BraveNewsResult> Results { get; init; } = [];

    /// <summary>Whether a Goggle changed the results.</summary>
    [JsonPropertyName("mutated_by_goggles")] public bool? MutatedByGoggles { get; init; }
}

/// <summary>A single news article.</summary>
public sealed record BraveNewsResult
{
    /// <summary>The result type, e.g. <c>news_result</c>.</summary>
    [JsonPropertyName("type")] public string? Type { get; init; }

    /// <summary>The article title.</summary>
    [JsonPropertyName("title")] public string? Title { get; init; }

    /// <summary>The article URL.</summary>
    [JsonPropertyName("url")] public string? Url { get; init; }

    /// <summary>A snippet of the article.</summary>
    [JsonPropertyName("description")] public string? Description { get; init; }

    /// <summary>A human-readable age, e.g. <c>3 hours ago</c>.</summary>
    [JsonPropertyName("age")] public string? Age { get; init; }

    /// <summary>When the article was published, usually an ISO 8601 timestamp.</summary>
    [JsonPropertyName("page_age")] public string? PageAge { get; init; }

    /// <summary>When Brave last fetched the article, usually an ISO 8601 timestamp.</summary>
    [JsonPropertyName("page_fetched")] public string? PageFetched { get; init; }

    /// <summary>Whether this is breaking news.</summary>
    [JsonPropertyName("breaking")] public bool? Breaking { get; init; }

    /// <summary>Whether the article is live coverage.</summary>
    [JsonPropertyName("is_live")] public bool? IsLive { get; init; }

    /// <summary>The publisher.</summary>
    [JsonPropertyName("profile")] public BraveProfile? Profile { get; init; }

    /// <summary>The URL split into display parts.</summary>
    [JsonPropertyName("meta_url")] public BraveMetaUrl? MetaUrl { get; init; }

    /// <summary>A thumbnail for the article.</summary>
    [JsonPropertyName("thumbnail")] public BraveThumbnail? Thumbnail { get; init; }

    /// <summary>Up to 5 extra excerpts, when <c>extra_snippets</c> is on and your plan includes it.</summary>
    [JsonPropertyName("extra_snippets")] public List<string>? ExtraSnippets { get; init; }
}
