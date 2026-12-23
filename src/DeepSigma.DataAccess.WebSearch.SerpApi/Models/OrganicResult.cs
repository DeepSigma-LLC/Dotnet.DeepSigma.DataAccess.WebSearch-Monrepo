using System.Text.Json;
using System.Text.Json.Serialization;

namespace DeepSigma.DataAccess.WebSearch.SerpApi;

/// <summary>One organic (non-ad) result (<c>organic_results[]</c>).</summary>
public sealed class OrganicResult
{
    /// <summary>The 1-based position on the results page.</summary>
    [JsonPropertyName("position")]
    public int? Position { get; set; }

    /// <summary>The result title.</summary>
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    /// <summary>The result URL.</summary>
    [JsonPropertyName("link")]
    public string? Link { get; set; }

    /// <summary>The engine's redirect URL for the result.</summary>
    [JsonPropertyName("redirect_link")]
    public string? RedirectLink { get; set; }

    /// <summary>The URL as displayed, e.g. <c>https://en.wikipedia.org › wiki › Coffee</c>.</summary>
    [JsonPropertyName("displayed_link")]
    public string? DisplayedLink { get; set; }

    /// <summary>A thumbnail image URL (often a base64 data URI).</summary>
    [JsonPropertyName("thumbnail")]
    public string? Thumbnail { get; set; }

    /// <summary>The site's favicon URL (often a base64 data URI).</summary>
    [JsonPropertyName("favicon")]
    public string? Favicon { get; set; }

    /// <summary>The publication date as displayed, e.g. <c>Mar 3, 2024</c> or <c>3 days ago</c>.</summary>
    [JsonPropertyName("date")]
    public string? Date { get; set; }

    /// <summary>The author, when shown.</summary>
    [JsonPropertyName("author")]
    public string? Author { get; set; }

    /// <summary>The description shown under the title.</summary>
    [JsonPropertyName("snippet")]
    public string? Snippet { get; set; }

    /// <summary>The words the engine highlighted in the snippet.</summary>
    [JsonPropertyName("snippet_highlighted_words")]
    public List<string>? SnippetHighlightedWords { get; set; }

    /// <summary>Sub-links shown under the result.</summary>
    [JsonPropertyName("sitelinks")]
    public Sitelinks? Sitelinks { get; set; }

    /// <summary>The site name, e.g. <c>Wikipedia</c>.</summary>
    [JsonPropertyName("source")]
    public string? Source { get; set; }

    /// <summary>The cached copy of the page.</summary>
    [JsonPropertyName("cached_page_link")]
    public string? CachedPageLink { get; set; }

    /// <summary>A search for similar pages.</summary>
    [JsonPropertyName("related_pages_link")]
    public string? RelatedPagesLink { get; set; }

    /// <summary>Every other field (rich snippets, about-this-result, key moments, ...) as raw JSON.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; set; }
}

/// <summary>Sub-links shown under a result (<c>sitelinks</c>).</summary>
public sealed class Sitelinks
{
    /// <summary>Sub-links shown in a row.</summary>
    [JsonPropertyName("inline")]
    public List<Sitelink>? Inline { get; set; }

    /// <summary>Sub-links shown as an expanded block.</summary>
    [JsonPropertyName("expanded")]
    public List<Sitelink>? Expanded { get; set; }
}

/// <summary>One sub-link under a result.</summary>
public sealed class Sitelink
{
    /// <summary>The sub-link title.</summary>
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    /// <summary>The sub-link URL.</summary>
    [JsonPropertyName("link")]
    public string? Link { get; set; }

    /// <summary>The sub-link description, when shown.</summary>
    [JsonPropertyName("snippet")]
    public string? Snippet { get; set; }
}
