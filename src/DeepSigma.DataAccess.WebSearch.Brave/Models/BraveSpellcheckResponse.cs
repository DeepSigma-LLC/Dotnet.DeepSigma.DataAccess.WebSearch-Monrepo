using System.Text.Json.Serialization;

namespace DeepSigma.DataAccess.WebSearch.Brave;

/// <summary>The response of a spellcheck request (<c>GET /spellcheck/search</c>).</summary>
public sealed record BraveSpellcheckResponse
{
    /// <summary>The response type: <c>spellcheck</c>.</summary>
    [JsonPropertyName("type")] public string? Type { get; init; }

    /// <summary>The query that was checked.</summary>
    [JsonPropertyName("query")] public BraveQuery? Query { get; init; }

    /// <summary>The corrected queries, best first. Empty when nothing needed correcting.</summary>
    [JsonPropertyName("results")] public List<BraveSpellcheckResult> Results { get; init; } = [];
}

/// <summary>A corrected query.</summary>
public sealed record BraveSpellcheckResult
{
    /// <summary>The corrected query.</summary>
    [JsonPropertyName("query")] public string? Query { get; init; }
}
