using System.Text.Json;
using System.Text.Json.Serialization;

namespace DeepSigma.DataAccess.WebSearch.Brave;

/// <summary>
/// The response of a web search (<c>GET /web/search</c>). Every section except <see cref="Type"/> is
/// <see langword="null"/> when Brave returned no data for it, or your plan does not include it.
/// </summary>
public sealed record BraveWebSearchResponse
{
    /// <summary>The response type: <c>search</c>.</summary>
    [JsonPropertyName("type")] public string? Type { get; init; }

    /// <summary>Information about the query Brave ran.</summary>
    [JsonPropertyName("query")] public BraveQuery? Query { get; init; }

    /// <summary>The web results.</summary>
    [JsonPropertyName("web")] public BraveWebResults? Web { get; init; }

    /// <summary>News results relevant to the query.</summary>
    [JsonPropertyName("news")] public BraveNewsResults? News { get; init; }

    /// <summary>Video results relevant to the query.</summary>
    [JsonPropertyName("videos")] public BraveVideoResults? Videos { get; init; }

    /// <summary>Forum discussions, as raw JSON (shape documented by Brave as <c>Discussions</c>).</summary>
    [JsonPropertyName("discussions")] public JsonElement? Discussions { get; init; }

    /// <summary>Frequently asked questions, as raw JSON (Brave's <c>FAQ</c>).</summary>
    [JsonPropertyName("faq")] public JsonElement? Faq { get; init; }

    /// <summary>The entity infobox, as raw JSON (Brave's <c>GraphInfobox</c>).</summary>
    [JsonPropertyName("infobox")] public JsonElement? Infobox { get; init; }

    /// <summary>Local results, as raw JSON (Brave's <c>Locations</c>).</summary>
    [JsonPropertyName("locations")] public JsonElement? Locations { get; init; }

    /// <summary>The suggested order of the sections, as raw JSON (Brave's <c>MixedResponse</c>).</summary>
    [JsonPropertyName("mixed")] public JsonElement? Mixed { get; init; }
}

/// <summary>The web results section of a web search (Brave's <c>web</c>).</summary>
public sealed record BraveWebResults
{
    /// <summary>The section type: <c>search</c>.</summary>
    [JsonPropertyName("type")] public string? Type { get; init; }

    /// <summary>The results in rank order.</summary>
    [JsonPropertyName("results")] public List<BraveWebResult> Results { get; init; } = [];

    /// <summary>Whether all the results are family friendly.</summary>
    [JsonPropertyName("family_friendly")] public bool? FamilyFriendly { get; init; }
}

/// <summary>A single web result (Brave's <c>SearchResult</c>).</summary>
public sealed record BraveWebResult
{
    /// <summary>The result type: <c>search_result</c>.</summary>
    [JsonPropertyName("type")] public string? Type { get; init; }

    /// <summary>The result subtype, e.g. <c>generic</c>, <c>article</c> or <c>video</c>.</summary>
    [JsonPropertyName("subtype")] public string? Subtype { get; init; }

    /// <summary>The page title.</summary>
    [JsonPropertyName("title")] public string? Title { get; init; }

    /// <summary>The page URL.</summary>
    [JsonPropertyName("url")] public string? Url { get; init; }

    /// <summary>A snippet of the page. Contains <c>&lt;strong&gt;</c> highlights unless <c>text_decorations=false</c>.</summary>
    [JsonPropertyName("description")] public string? Description { get; init; }

    /// <summary>A human-readable age, e.g. <c>2 days ago</c> or <c>January 5, 2024</c>.</summary>
    [JsonPropertyName("age")] public string? Age { get; init; }

    /// <summary>When the page was published or last changed, usually an ISO 8601 timestamp.</summary>
    [JsonPropertyName("page_age")] public string? PageAge { get; init; }

    /// <summary>When Brave last fetched the page, usually an ISO 8601 timestamp.</summary>
    [JsonPropertyName("page_fetched")] public string? PageFetched { get; init; }

    /// <summary>The page language, e.g. <c>en</c>.</summary>
    [JsonPropertyName("language")] public string? Language { get; init; }

    /// <summary>Whether the page is family friendly.</summary>
    [JsonPropertyName("family_friendly")] public bool? FamilyFriendly { get; init; }

    /// <summary>Whether the result is live content (e.g. a live stream).</summary>
    [JsonPropertyName("is_live")] public bool? IsLive { get; init; }

    /// <summary>Whether the source is local.</summary>
    [JsonPropertyName("is_source_local")] public bool? IsSourceLocal { get; init; }

    /// <summary>The site or author the page belongs to.</summary>
    [JsonPropertyName("profile")] public BraveProfile? Profile { get; init; }

    /// <summary>The URL split into display parts.</summary>
    [JsonPropertyName("meta_url")] public BraveMetaUrl? MetaUrl { get; init; }

    /// <summary>A thumbnail for the page.</summary>
    [JsonPropertyName("thumbnail")] public BraveThumbnail? Thumbnail { get; init; }

    /// <summary>Up to 5 extra excerpts from the page, when <c>extra_snippets</c> is on and your plan includes it.</summary>
    [JsonPropertyName("extra_snippets")] public List<string>? ExtraSnippets { get; init; }

    /// <summary>Deep links into the site (sub-pages, buttons), as raw JSON.</summary>
    [JsonPropertyName("deep_results")] public JsonElement? DeepResults { get; init; }
}
