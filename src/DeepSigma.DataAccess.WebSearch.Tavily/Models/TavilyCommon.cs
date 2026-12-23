using System.Text.Json;
using System.Text.Json.Serialization;

namespace DeepSigma.DataAccess.WebSearch.Tavily;

/// <summary>Fields every Tavily POST response shares: timing, credit usage and the support request id.</summary>
public abstract class TavilyResponseBase
{
    /// <summary>Seconds Tavily took to answer (<c>response_time</c>).</summary>
    [JsonPropertyName("response_time")]
    public decimal? ResponseTime { get; set; }

    /// <summary>Credits used (<c>usage</c>). Present when the request set <c>include_usage</c>.</summary>
    [JsonPropertyName("usage")]
    public TavilyRequestUsage? Usage { get; set; }

    /// <summary>The request id to quote to Tavily support (<c>request_id</c>).</summary>
    [JsonPropertyName("request_id")]
    public string? RequestId { get; set; }

    /// <summary>Fields this package does not model yet, keyed by their wire name.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; set; }
}

/// <summary>Credits one request used (<c>usage</c>).</summary>
public sealed class TavilyRequestUsage
{
    /// <summary>Credits charged (<c>credits</c>). May be 0 until a per-5 or per-10 billing unit completes.</summary>
    [JsonPropertyName("credits")]
    public decimal? Credits { get; set; }
}

/// <summary>An image URL, with a description when <c>include_image_descriptions</c> was set.</summary>
/// <remarks>Tavily returns plain URL strings when descriptions are off and objects when they are on; both parse to this type.</remarks>
public sealed class TavilyImage
{
    /// <summary>The image URL (<c>url</c>).</summary>
    [JsonPropertyName("url")]
    public string? Url { get; set; }

    /// <summary>An LLM-generated description of the image (<c>description</c>), when requested.</summary>
    [JsonPropertyName("description")]
    public string? Description { get; set; }
}
