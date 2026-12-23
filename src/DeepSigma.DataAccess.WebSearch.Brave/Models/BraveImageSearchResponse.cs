using System.Text.Json.Serialization;

namespace DeepSigma.DataAccess.WebSearch.Brave;

/// <summary>The response of an image search (<c>GET /images/search</c>).</summary>
public sealed record BraveImageSearchResponse
{
    /// <summary>The response type: <c>images</c>.</summary>
    [JsonPropertyName("type")] public string? Type { get; init; }

    /// <summary>Information about the query Brave ran.</summary>
    [JsonPropertyName("query")] public BraveQuery? Query { get; init; }

    /// <summary>The image results in rank order.</summary>
    [JsonPropertyName("results")] public List<BraveImageResult> Results { get; init; } = [];

    /// <summary>Extra flags about the results.</summary>
    [JsonPropertyName("extra")] public BraveExtra? Extra { get; init; }
}

/// <summary>A single image result.</summary>
public sealed record BraveImageResult
{
    /// <summary>The result type: <c>image_result</c>.</summary>
    [JsonPropertyName("type")] public string? Type { get; init; }

    /// <summary>The title of the page the image is on.</summary>
    [JsonPropertyName("title")] public string? Title { get; init; }

    /// <summary>The URL of the page the image is on.</summary>
    [JsonPropertyName("url")] public string? Url { get; init; }

    /// <summary>The source domain, e.g. <c>wikipedia.org</c>.</summary>
    [JsonPropertyName("source")] public string? Source { get; init; }

    /// <summary>When Brave last fetched the page, usually an ISO 8601 timestamp.</summary>
    [JsonPropertyName("page_fetched")] public string? PageFetched { get; init; }

    /// <summary>The thumbnail served by Brave's image proxy.</summary>
    [JsonPropertyName("thumbnail")] public BraveImageThumbnail? Thumbnail { get; init; }

    /// <summary>The full-size image.</summary>
    [JsonPropertyName("properties")] public BraveImageProperties? Properties { get; init; }

    /// <summary>The page URL split into display parts.</summary>
    [JsonPropertyName("meta_url")] public BraveMetaUrl? MetaUrl { get; init; }

    /// <summary>How confident Brave is that the image matches: <c>low</c>, <c>medium</c> or <c>high</c>.</summary>
    [JsonPropertyName("confidence")] public string? Confidence { get; init; }
}

/// <summary>An image thumbnail.</summary>
public sealed record BraveImageThumbnail
{
    /// <summary>The thumbnail URL.</summary>
    [JsonPropertyName("src")] public string? Src { get; init; }

    /// <summary>The thumbnail width in pixels.</summary>
    [JsonPropertyName("width")] public int? Width { get; init; }

    /// <summary>The thumbnail height in pixels.</summary>
    [JsonPropertyName("height")] public int? Height { get; init; }
}

/// <summary>The full-size image (Brave's <c>properties</c>).</summary>
public sealed record BraveImageProperties
{
    /// <summary>The original image URL.</summary>
    [JsonPropertyName("url")] public string? Url { get; init; }

    /// <summary>A low-resolution placeholder URL.</summary>
    [JsonPropertyName("placeholder")] public string? Placeholder { get; init; }

    /// <summary>The image width in pixels.</summary>
    [JsonPropertyName("width")] public int? Width { get; init; }

    /// <summary>The image height in pixels.</summary>
    [JsonPropertyName("height")] public int? Height { get; init; }
}
