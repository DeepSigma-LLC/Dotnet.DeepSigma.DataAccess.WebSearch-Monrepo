using System.Text.Json.Serialization;
using DeepSigma.DataAccess.WebSearch.Brave.Converters;

namespace DeepSigma.DataAccess.WebSearch.Brave;

/// <summary>The response of a video search (<c>GET /videos/search</c>).</summary>
public sealed record BraveVideoSearchResponse
{
    /// <summary>The response type: <c>videos</c>.</summary>
    [JsonPropertyName("type")] public string? Type { get; init; }

    /// <summary>Information about the query Brave ran.</summary>
    [JsonPropertyName("query")] public BraveQuery? Query { get; init; }

    /// <summary>The video results in rank order.</summary>
    [JsonPropertyName("results")] public List<BraveVideoResult> Results { get; init; } = [];

    /// <summary>Extra flags about the results.</summary>
    [JsonPropertyName("extra")] public BraveExtra? Extra { get; init; }
}

/// <summary>The videos section of a web search (Brave's <c>videos</c>).</summary>
public sealed record BraveVideoResults
{
    /// <summary>The section type: <c>videos</c>.</summary>
    [JsonPropertyName("type")] public string? Type { get; init; }

    /// <summary>The video results in rank order.</summary>
    [JsonPropertyName("results")] public List<BraveVideoResult> Results { get; init; } = [];

    /// <summary>Whether a Goggle changed the results.</summary>
    [JsonPropertyName("mutated_by_goggles")] public bool? MutatedByGoggles { get; init; }
}

/// <summary>A single video result.</summary>
public sealed record BraveVideoResult
{
    /// <summary>The result type: <c>video_result</c>.</summary>
    [JsonPropertyName("type")] public string? Type { get; init; }

    /// <summary>The video title.</summary>
    [JsonPropertyName("title")] public string? Title { get; init; }

    /// <summary>The video page URL.</summary>
    [JsonPropertyName("url")] public string? Url { get; init; }

    /// <summary>A description of the video.</summary>
    [JsonPropertyName("description")] public string? Description { get; init; }

    /// <summary>A human-readable age, e.g. <c>2 weeks ago</c>.</summary>
    [JsonPropertyName("age")] public string? Age { get; init; }

    /// <summary>When the video was published, usually an ISO 8601 timestamp.</summary>
    [JsonPropertyName("page_age")] public string? PageAge { get; init; }

    /// <summary>When Brave last fetched the page, usually an ISO 8601 timestamp.</summary>
    [JsonPropertyName("page_fetched")] public string? PageFetched { get; init; }

    /// <summary>Video details: duration, views, creator.</summary>
    [JsonPropertyName("video")] public BraveVideoData? Video { get; init; }

    /// <summary>The URL split into display parts.</summary>
    [JsonPropertyName("meta_url")] public BraveMetaUrl? MetaUrl { get; init; }

    /// <summary>A thumbnail for the video.</summary>
    [JsonPropertyName("thumbnail")] public BraveThumbnail? Thumbnail { get; init; }
}

/// <summary>Details of a video (Brave's <c>video</c>).</summary>
public sealed record BraveVideoData
{
    /// <summary>The duration as text, e.g. <c>12:34</c>.</summary>
    [JsonPropertyName("duration")] public string? Duration { get; init; }

    /// <summary>The view count. Brave sends it as a number or a string; both read here.</summary>
    [JsonPropertyName("views")]
    [JsonConverter(typeof(FlexibleInt64Converter))]
    public long? Views { get; init; }

    /// <summary>The channel or creator name.</summary>
    [JsonPropertyName("creator")] public string? Creator { get; init; }

    /// <summary>The hosting platform, e.g. <c>YouTube</c>.</summary>
    [JsonPropertyName("publisher")] public string? Publisher { get; init; }

    /// <summary>Whether watching requires a subscription.</summary>
    [JsonPropertyName("requires_subscription")] public bool? RequiresSubscription { get; init; }

    /// <summary>Tags on the video.</summary>
    [JsonPropertyName("tags")] public List<string>? Tags { get; init; }

    /// <summary>The author.</summary>
    [JsonPropertyName("author")] public BraveProfile? Author { get; init; }
}
