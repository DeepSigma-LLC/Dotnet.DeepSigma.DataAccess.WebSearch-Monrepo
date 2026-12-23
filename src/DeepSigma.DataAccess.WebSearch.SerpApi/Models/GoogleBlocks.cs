using System.Text.Json;
using System.Text.Json.Serialization;

namespace DeepSigma.DataAccess.WebSearch.SerpApi;

/// <summary>Google's direct answer or featured snippet (<c>answer_box</c>).</summary>
/// <remarks>The shape varies with <see cref="Type"/>; fields with no typed property are kept in <see cref="AdditionalData"/>.</remarks>
public sealed class AnswerBox
{
    /// <summary>The kind of answer box, e.g. <c>organic_result</c>, <c>calculator_result</c>, <c>weather_result</c>.</summary>
    [JsonPropertyName("type")]
    public string? Type { get; set; }

    /// <summary>The title, when shown.</summary>
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    /// <summary>The direct answer, when shown.</summary>
    [JsonPropertyName("answer")]
    public string? Answer { get; set; }

    /// <summary>The featured snippet text, when shown.</summary>
    [JsonPropertyName("snippet")]
    public string? Snippet { get; set; }

    /// <summary>The words highlighted in the snippet.</summary>
    [JsonPropertyName("snippet_highlighted_words")]
    public List<string>? SnippetHighlightedWords { get; set; }

    /// <summary>The source page URL, when shown.</summary>
    [JsonPropertyName("link")]
    public string? Link { get; set; }

    /// <summary>The source URL as displayed.</summary>
    [JsonPropertyName("displayed_link")]
    public string? DisplayedLink { get; set; }

    /// <summary>The date shown, when any.</summary>
    [JsonPropertyName("date")]
    public string? Date { get; set; }

    /// <summary>A thumbnail image URL, when shown.</summary>
    [JsonPropertyName("thumbnail")]
    public string? Thumbnail { get; set; }

    /// <summary>List items, for list-style snippets.</summary>
    [JsonPropertyName("list")]
    public List<string>? List { get; set; }

    /// <summary>Every other field as raw JSON.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; set; }
}

/// <summary>Google's knowledge panel (<c>knowledge_graph</c>).</summary>
public sealed class KnowledgeGraph
{
    /// <summary>The entity's name.</summary>
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    /// <summary>The entity's type as shown, e.g. <c>Technology company</c>.</summary>
    [JsonPropertyName("type")]
    public string? Type { get; set; }

    /// <summary>The entity type SerpApi assigned, e.g. <c>companies</c>.</summary>
    [JsonPropertyName("entity_type")]
    public string? EntityType { get; set; }

    /// <summary>Google's knowledge-graph id, e.g. <c>/m/0k8z</c>.</summary>
    [JsonPropertyName("kgmid")]
    public string? Kgmid { get; set; }

    /// <summary>The entity's description.</summary>
    [JsonPropertyName("description")]
    public string? Description { get; set; }

    /// <summary>Where the description comes from.</summary>
    [JsonPropertyName("source")]
    public KnowledgeGraphSource? Source { get; set; }

    /// <summary>The entity's website.</summary>
    [JsonPropertyName("website")]
    public string? Website { get; set; }

    /// <summary>An image URL.</summary>
    [JsonPropertyName("image")]
    public string? Image { get; set; }

    /// <summary>A Google search for the entity.</summary>
    [JsonPropertyName("knowledge_graph_search_link")]
    public string? KnowledgeGraphSearchLink { get; set; }

    /// <summary>The same search through SerpApi.</summary>
    [JsonPropertyName("serpapi_knowledge_graph_search_link")]
    public string? SerpApiKnowledgeGraphSearchLink { get; set; }

    /// <summary>Every other field (founders, headquarters, profiles, ...) as raw JSON.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; set; }
}

/// <summary>The source of a knowledge-panel description.</summary>
public sealed class KnowledgeGraphSource
{
    /// <summary>The source name, e.g. <c>Wikipedia</c>.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>The source URL.</summary>
    [JsonPropertyName("link")]
    public string? Link { get; set; }
}

/// <summary>A "People also ask" question (<c>related_questions[]</c>).</summary>
public sealed class RelatedQuestion
{
    /// <summary>The question.</summary>
    [JsonPropertyName("question")]
    public string? Question { get; set; }

    /// <summary>The answer's kind, e.g. <c>featured_snippet</c> or <c>ai_overview</c>.</summary>
    [JsonPropertyName("type")]
    public string? Type { get; set; }

    /// <summary>The answer text.</summary>
    [JsonPropertyName("snippet")]
    public string? Snippet { get; set; }

    /// <summary>The title of the page the answer comes from.</summary>
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    /// <summary>The URL of the page the answer comes from.</summary>
    [JsonPropertyName("link")]
    public string? Link { get; set; }

    /// <summary>That URL as displayed.</summary>
    [JsonPropertyName("displayed_link")]
    public string? DisplayedLink { get; set; }

    /// <summary>The date shown, when any.</summary>
    [JsonPropertyName("date")]
    public string? Date { get; set; }

    /// <summary>A SerpApi link that expands this question into more questions.</summary>
    [JsonPropertyName("serpapi_link")]
    public string? SerpApiLink { get; set; }

    /// <summary>Every other field as raw JSON.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; set; }
}
