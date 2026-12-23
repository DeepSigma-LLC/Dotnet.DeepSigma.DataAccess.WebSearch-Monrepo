using System.Text.Json.Serialization;

namespace DeepSigma.DataAccess.WebSearch.Brave;

/// <summary>The response of an autosuggest request (<c>GET /suggest/search</c>).</summary>
public sealed record BraveSuggestResponse
{
    /// <summary>The response type: <c>suggest</c>.</summary>
    [JsonPropertyName("type")] public string? Type { get; init; }

    /// <summary>The query that was completed.</summary>
    [JsonPropertyName("query")] public BraveQuery? Query { get; init; }

    /// <summary>The suggestions, best first.</summary>
    [JsonPropertyName("results")] public List<BraveSuggestion> Results { get; init; } = [];
}

/// <summary>A single query suggestion.</summary>
public sealed record BraveSuggestion
{
    /// <summary>The suggested query.</summary>
    [JsonPropertyName("query")] public string? Query { get; init; }

    /// <summary>The suggestion kind: <c>query</c>, <c>entity</c> or <c>calculator</c>. Treat unknown values as <c>query</c>.</summary>
    [JsonPropertyName("type")] public string? Type { get; init; }

    /// <summary>Whether the suggestion is an entity (deprecated by Brave; use <see cref="Type"/>). Rich results only.</summary>
    [JsonPropertyName("is_entity")] public bool? IsEntity { get; init; }

    /// <summary>The entity title. Rich results only.</summary>
    [JsonPropertyName("title")] public string? Title { get; init; }

    /// <summary>The entity description. Rich results only.</summary>
    [JsonPropertyName("description")] public string? Description { get; init; }

    /// <summary>An entity image URL. Rich results only.</summary>
    [JsonPropertyName("img")] public string? Img { get; init; }
}
