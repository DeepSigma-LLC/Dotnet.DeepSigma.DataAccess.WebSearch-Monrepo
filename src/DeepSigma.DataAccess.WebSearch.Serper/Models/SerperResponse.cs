using System.Text.Json;
using System.Text.Json.Serialization;

namespace DeepSigma.DataAccess.WebSearch.Serper;

/// <summary>Fields every Serper response shares: the echoed parameters and the credits charged.</summary>
public abstract class SerperResponse
{
    /// <summary>The parameters Serper used (<c>searchParameters</c>).</summary>
    [JsonPropertyName("searchParameters")]
    public SearchParameters? SearchParameters { get; set; }

    /// <summary>The credits this request cost (<c>credits</c>), when Serper reports it.</summary>
    [JsonPropertyName("credits")]
    public int? Credits { get; set; }

    /// <summary>Every other top-level block this package does not model, as raw JSON.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; set; }
}

/// <summary>The parameters Serper used for a request (<c>searchParameters</c>).</summary>
public sealed class SearchParameters
{
    /// <summary>The query (<c>q</c>).</summary>
    [JsonPropertyName("q")]
    public string? Query { get; set; }

    /// <summary>The country (<c>gl</c>).</summary>
    [JsonPropertyName("gl")]
    public string? Country { get; set; }

    /// <summary>The interface language (<c>hl</c>).</summary>
    [JsonPropertyName("hl")]
    public string? Language { get; set; }

    /// <summary>The location (<c>location</c>).</summary>
    [JsonPropertyName("location")]
    public string? Location { get; set; }

    /// <summary>The results per page (<c>num</c>).</summary>
    [JsonPropertyName("num")]
    public int? Num { get; set; }

    /// <summary>The page (<c>page</c>).</summary>
    [JsonPropertyName("page")]
    public int? Page { get; set; }

    /// <summary>The Google <c>tbs</c> filter.</summary>
    [JsonPropertyName("tbs")]
    public string? Tbs { get; set; }

    /// <summary>Whether autocorrect was on (<c>autocorrect</c>).</summary>
    [JsonPropertyName("autocorrect")]
    public bool? Autocorrect { get; set; }

    /// <summary>The search type, e.g. <c>search</c>, <c>news</c>, <c>images</c> (<c>type</c>).</summary>
    [JsonPropertyName("type")]
    public string? Type { get; set; }

    /// <summary>The engine, normally <c>google</c> (<c>engine</c>).</summary>
    [JsonPropertyName("engine")]
    public string? Engine { get; set; }
}
