using System.Text.Json;
using System.Text.Json.Serialization;

namespace DeepSigma.DataAccess.WebSearch.Brave;

/// <summary>The error body Brave returns with a failed request (<c>"type": "ErrorResponse"</c>).</summary>
public sealed record BraveErrorResponse
{
    /// <summary>The response type: <c>ErrorResponse</c>.</summary>
    [JsonPropertyName("type")] public string? Type { get; init; }

    /// <summary>The error details.</summary>
    [JsonPropertyName("error")] public BraveError? Error { get; init; }

    /// <summary>When the error happened, as Unix seconds.</summary>
    [JsonPropertyName("time")] public long? Time { get; init; }
}

/// <summary>Details of a Brave API error.</summary>
public sealed record BraveError
{
    /// <summary>A unique id for the error, useful when contacting Brave support.</summary>
    [JsonPropertyName("id")] public string? Id { get; init; }

    /// <summary>The HTTP status code.</summary>
    [JsonPropertyName("status")] public int? Status { get; init; }

    /// <summary>The error code, e.g. <c>SUBSCRIPTION_TOKEN_INVALID</c>, <c>RATE_LIMITED</c> or <c>QUOTA_LIMITED</c>.</summary>
    [JsonPropertyName("code")] public string? Code { get; init; }

    /// <summary>A human-readable explanation.</summary>
    [JsonPropertyName("detail")] public string? Detail { get; init; }

    /// <summary>Extra details (e.g. the plan or limits involved), as raw JSON.</summary>
    [JsonPropertyName("meta")] public JsonElement? Meta { get; init; }
}
