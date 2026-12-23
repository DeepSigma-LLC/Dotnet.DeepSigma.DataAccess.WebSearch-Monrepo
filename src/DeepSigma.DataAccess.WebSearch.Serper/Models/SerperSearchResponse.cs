using System.Text.Json;
using System.Text.Json.Serialization;
using DeepSigma.DataAccess.WebSearch.Serper.Converters;

namespace DeepSigma.DataAccess.WebSearch.Serper;

/// <summary>A Google web search response (<c>/search</c>).</summary>
public sealed class SerperSearchResponse : SerperResponse
{
    /// <summary>The knowledge panel, when Google shows one (<c>knowledgeGraph</c>).</summary>
    [JsonPropertyName("knowledgeGraph")]
    public KnowledgeGraph? KnowledgeGraph { get; set; }

    /// <summary>The direct answer or featured snippet, when Google shows one (<c>answerBox</c>).</summary>
    [JsonPropertyName("answerBox")]
    public AnswerBox? AnswerBox { get; set; }

    /// <summary>The organic results (<c>organic</c>). Empty when nothing was found.</summary>
    [JsonPropertyName("organic")]
    public List<OrganicResult> Organic { get; set; } = [];

    /// <summary>News carousel entries (<c>topStories</c>).</summary>
    [JsonPropertyName("topStories")]
    public List<TopStory> TopStories { get; set; } = [];

    /// <summary>"People also ask" questions (<c>peopleAlsoAsk</c>).</summary>
    [JsonPropertyName("peopleAlsoAsk")]
    public List<PeopleAlsoAsk> PeopleAlsoAsk { get; set; } = [];

    /// <summary>Related searches (<c>relatedSearches</c>).</summary>
    [JsonPropertyName("relatedSearches")]
    public List<RelatedSearch> RelatedSearches { get; set; } = [];
}

/// <summary>One organic web result (<c>organic[]</c>).</summary>
public sealed class OrganicResult
{
    /// <summary>The result title.</summary>
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    /// <summary>The result URL.</summary>
    [JsonPropertyName("link")]
    public string? Link { get; set; }

    /// <summary>The description shown under the title.</summary>
    [JsonPropertyName("snippet")]
    public string? Snippet { get; set; }

    /// <summary>The 1-based position on the results page.</summary>
    [JsonPropertyName("position")]
    public int? Position { get; set; }

    /// <summary>The date shown with the result, e.g. <c>Mar 3, 2024</c> or <c>3 days ago</c>.</summary>
    [JsonPropertyName("date")]
    public string? Date { get; set; }

    /// <summary>Sub-links shown under the result.</summary>
    [JsonPropertyName("sitelinks")]
    public List<Sitelink>? Sitelinks { get; set; }

    /// <summary>Labelled facts shown with the result, e.g. <c>"Missing": "coffee"</c>.</summary>
    [JsonPropertyName("attributes")]
    public Dictionary<string, string>? Attributes { get; set; }

    /// <summary>The review rating, for results with review stars.</summary>
    [JsonPropertyName("rating")]
    public decimal? Rating { get; set; }

    /// <summary>The number of reviews, for results with review stars.</summary>
    [JsonPropertyName("ratingCount")]
    public int? RatingCount { get; set; }

    /// <summary>Every other field as raw JSON.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; set; }
}

/// <summary>A sub-link under an organic result (<c>sitelinks[]</c>).</summary>
public sealed class Sitelink
{
    /// <summary>The link text.</summary>
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    /// <summary>The link URL.</summary>
    [JsonPropertyName("link")]
    public string? Link { get; set; }
}

/// <summary>Google's knowledge panel (<c>knowledgeGraph</c>).</summary>
public sealed class KnowledgeGraph
{
    /// <summary>The entity name.</summary>
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    /// <summary>The entity type, e.g. <c>Technology company</c>.</summary>
    [JsonPropertyName("type")]
    public string? Type { get; set; }

    /// <summary>The entity's website.</summary>
    [JsonPropertyName("website")]
    public string? Website { get; set; }

    /// <summary>An image of the entity.</summary>
    [JsonPropertyName("imageUrl")]
    public string? ImageUrl { get; set; }

    /// <summary>A short description.</summary>
    [JsonPropertyName("description")]
    public string? Description { get; set; }

    /// <summary>Where the description comes from, e.g. <c>Wikipedia</c>.</summary>
    [JsonPropertyName("descriptionSource")]
    public string? DescriptionSource { get; set; }

    /// <summary>The URL of the description's source.</summary>
    [JsonPropertyName("descriptionLink")]
    public string? DescriptionLink { get; set; }

    /// <summary>Labelled facts, e.g. <c>"Founded": "1998"</c>.</summary>
    [JsonPropertyName("attributes")]
    public Dictionary<string, string>? Attributes { get; set; }

    /// <summary>Every other field as raw JSON.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; set; }
}

/// <summary>A direct answer or featured snippet (<c>answerBox</c>).</summary>
public sealed class AnswerBox
{
    /// <summary>The title of the answer's source page.</summary>
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    /// <summary>The direct answer, e.g. <c>1.0 x 10^9</c>.</summary>
    [JsonPropertyName("answer")]
    public string? Answer { get; set; }

    /// <summary>The featured snippet text.</summary>
    [JsonPropertyName("snippet")]
    public string? Snippet { get; set; }

    /// <summary>The highlighted parts of the snippet.</summary>
    [JsonPropertyName("snippetHighlighted")]
    public List<string>? SnippetHighlighted { get; set; }

    /// <summary>The source page URL.</summary>
    [JsonPropertyName("link")]
    public string? Link { get; set; }

    /// <summary>The date shown with the answer.</summary>
    [JsonPropertyName("date")]
    public string? Date { get; set; }

    /// <summary>Every other field as raw JSON.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; set; }
}

/// <summary>A "People also ask" entry (<c>peopleAlsoAsk[]</c>).</summary>
public sealed class PeopleAlsoAsk
{
    /// <summary>The question.</summary>
    [JsonPropertyName("question")]
    public string? Question { get; set; }

    /// <summary>The answer snippet.</summary>
    [JsonPropertyName("snippet")]
    public string? Snippet { get; set; }

    /// <summary>The title of the answer's source page.</summary>
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    /// <summary>The source page URL.</summary>
    [JsonPropertyName("link")]
    public string? Link { get; set; }
}

/// <summary>A related search (<c>relatedSearches[]</c>).</summary>
public sealed class RelatedSearch
{
    /// <summary>The suggested query.</summary>
    [JsonPropertyName("query")]
    public string? Query { get; set; }
}

/// <summary>A news carousel entry (<c>topStories[]</c>).</summary>
public sealed class TopStory
{
    /// <summary>The headline.</summary>
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    /// <summary>The article URL.</summary>
    [JsonPropertyName("link")]
    public string? Link { get; set; }

    /// <summary>The publisher.</summary>
    [JsonPropertyName("source")]
    public string? Source { get; set; }

    /// <summary>The date shown, e.g. <c>2 hours ago</c>.</summary>
    [JsonPropertyName("date")]
    public string? Date { get; set; }

    /// <summary>A thumbnail URL (often a base64 data URI).</summary>
    [JsonPropertyName("imageUrl")]
    public string? ImageUrl { get; set; }
}

/// <summary>A news article (<c>news[]</c>).</summary>
public sealed class NewsResult
{
    /// <summary>The headline.</summary>
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    /// <summary>The article URL.</summary>
    [JsonPropertyName("link")]
    public string? Link { get; set; }

    /// <summary>The article summary.</summary>
    [JsonPropertyName("snippet")]
    public string? Snippet { get; set; }

    /// <summary>The date shown, e.g. <c>2 weeks ago</c>.</summary>
    [JsonPropertyName("date")]
    public string? Date { get; set; }

    /// <summary>The publisher.</summary>
    [JsonPropertyName("source")]
    public string? Source { get; set; }

    /// <summary>A thumbnail URL (often a base64 data URI).</summary>
    [JsonPropertyName("imageUrl")]
    public string? ImageUrl { get; set; }

    /// <summary>The 1-based position.</summary>
    [JsonPropertyName("position")]
    public int? Position { get; set; }
}

/// <summary>An image result (<c>images[]</c>).</summary>
public sealed class ImageResult
{
    /// <summary>The image title.</summary>
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    /// <summary>The full-size image URL.</summary>
    [JsonPropertyName("imageUrl")]
    public string? ImageUrl { get; set; }

    /// <summary>The image width in pixels.</summary>
    [JsonPropertyName("imageWidth")]
    public int? ImageWidth { get; set; }

    /// <summary>The image height in pixels.</summary>
    [JsonPropertyName("imageHeight")]
    public int? ImageHeight { get; set; }

    /// <summary>The thumbnail URL.</summary>
    [JsonPropertyName("thumbnailUrl")]
    public string? ThumbnailUrl { get; set; }

    /// <summary>The thumbnail width in pixels.</summary>
    [JsonPropertyName("thumbnailWidth")]
    public int? ThumbnailWidth { get; set; }

    /// <summary>The thumbnail height in pixels.</summary>
    [JsonPropertyName("thumbnailHeight")]
    public int? ThumbnailHeight { get; set; }

    /// <summary>The site name.</summary>
    [JsonPropertyName("source")]
    public string? Source { get; set; }

    /// <summary>The site's domain.</summary>
    [JsonPropertyName("domain")]
    public string? Domain { get; set; }

    /// <summary>The page that contains the image.</summary>
    [JsonPropertyName("link")]
    public string? Link { get; set; }

    /// <summary>The Google Images URL for the result.</summary>
    [JsonPropertyName("googleUrl")]
    public string? GoogleUrl { get; set; }

    /// <summary>The 1-based position.</summary>
    [JsonPropertyName("position")]
    public int? Position { get; set; }
}

/// <summary>A video result (<c>videos[]</c>).</summary>
public sealed class VideoResult
{
    /// <summary>The video title.</summary>
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    /// <summary>The video page URL.</summary>
    [JsonPropertyName("link")]
    public string? Link { get; set; }

    /// <summary>The description.</summary>
    [JsonPropertyName("snippet")]
    public string? Snippet { get; set; }

    /// <summary>A thumbnail URL.</summary>
    [JsonPropertyName("imageUrl")]
    public string? ImageUrl { get; set; }

    /// <summary>The direct video URL, when given.</summary>
    [JsonPropertyName("videoUrl")]
    public string? VideoUrl { get; set; }

    /// <summary>The duration as shown, e.g. <c>3:28</c>.</summary>
    [JsonPropertyName("duration")]
    public string? Duration { get; set; }

    /// <summary>The platform, e.g. <c>YouTube</c>.</summary>
    [JsonPropertyName("source")]
    public string? Source { get; set; }

    /// <summary>The channel or uploader.</summary>
    [JsonPropertyName("channel")]
    public string? Channel { get; set; }

    /// <summary>The date shown.</summary>
    [JsonPropertyName("date")]
    public string? Date { get; set; }

    /// <summary>The 1-based position.</summary>
    [JsonPropertyName("position")]
    public int? Position { get; set; }
}

/// <summary>A local business or place (<c>places[]</c>).</summary>
public sealed class PlaceResult
{
    /// <summary>The 1-based position.</summary>
    [JsonPropertyName("position")]
    public int? Position { get; set; }

    /// <summary>The place name.</summary>
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    /// <summary>The street address.</summary>
    [JsonPropertyName("address")]
    public string? Address { get; set; }

    /// <summary>The latitude.</summary>
    [JsonPropertyName("latitude")]
    public double? Latitude { get; set; }

    /// <summary>The longitude.</summary>
    [JsonPropertyName("longitude")]
    public double? Longitude { get; set; }

    /// <summary>The average rating.</summary>
    [JsonPropertyName("rating")]
    public decimal? Rating { get; set; }

    /// <summary>The number of ratings.</summary>
    [JsonPropertyName("ratingCount")]
    public int? RatingCount { get; set; }

    /// <summary>The business category, e.g. <c>Coffee shop</c>.</summary>
    [JsonPropertyName("category")]
    public string? Category { get; set; }

    /// <summary>The phone number.</summary>
    [JsonPropertyName("phoneNumber")]
    public string? PhoneNumber { get; set; }

    /// <summary>The website.</summary>
    [JsonPropertyName("website")]
    public string? Website { get; set; }

    /// <summary>Google's customer id for the place.</summary>
    [JsonPropertyName("cid")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Cid { get; set; }

    /// <summary>Every other field as raw JSON.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; set; }
}

/// <summary>A product listing (<c>shopping[]</c>).</summary>
public sealed class ShoppingResult
{
    /// <summary>The product title.</summary>
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    /// <summary>The merchant.</summary>
    [JsonPropertyName("source")]
    public string? Source { get; set; }

    /// <summary>The product URL.</summary>
    [JsonPropertyName("link")]
    public string? Link { get; set; }

    /// <summary>The price as shown, e.g. <c>$104.97</c>.</summary>
    [JsonPropertyName("price")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Price { get; set; }

    /// <summary>The delivery note, e.g. <c>Free delivery</c>.</summary>
    [JsonPropertyName("delivery")]
    public string? Delivery { get; set; }

    /// <summary>A product image URL.</summary>
    [JsonPropertyName("imageUrl")]
    public string? ImageUrl { get; set; }

    /// <summary>The average rating.</summary>
    [JsonPropertyName("rating")]
    public decimal? Rating { get; set; }

    /// <summary>The number of ratings.</summary>
    [JsonPropertyName("ratingCount")]
    public int? RatingCount { get; set; }

    /// <summary>The offers note, e.g. <c>50+</c>.</summary>
    [JsonPropertyName("offers")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? Offers { get; set; }

    /// <summary>Google's product id.</summary>
    [JsonPropertyName("productId")]
    [JsonConverter(typeof(FlexibleStringConverter))]
    public string? ProductId { get; set; }

    /// <summary>The 1-based position.</summary>
    [JsonPropertyName("position")]
    public int? Position { get; set; }
}

/// <summary>A Google Scholar result (<c>organic[]</c> of <c>/scholar</c>).</summary>
public sealed class ScholarResult
{
    /// <summary>The paper title.</summary>
    [JsonPropertyName("title")]
    public string? Title { get; set; }

    /// <summary>The paper URL.</summary>
    [JsonPropertyName("link")]
    public string? Link { get; set; }

    /// <summary>Authors, venue and year as shown, e.g. <c>A Smith, B Jones - Nature, 2019 - nature.com</c>.</summary>
    [JsonPropertyName("publicationInfo")]
    public string? PublicationInfo { get; set; }

    /// <summary>The abstract snippet.</summary>
    [JsonPropertyName("snippet")]
    public string? Snippet { get; set; }

    /// <summary>The publication year.</summary>
    [JsonPropertyName("year")]
    public int? Year { get; set; }

    /// <summary>The citation count.</summary>
    [JsonPropertyName("citedBy")]
    public int? CitedBy { get; set; }

    /// <summary>A PDF URL, when Google Scholar has one.</summary>
    [JsonPropertyName("pdfUrl")]
    public string? PdfUrl { get; set; }

    /// <summary>Google Scholar's id for the result.</summary>
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    /// <summary>Every other field as raw JSON.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; set; }
}

/// <summary>An autocomplete suggestion (<c>suggestions[]</c>).</summary>
public sealed class AutocompleteSuggestion
{
    /// <summary>The suggested query.</summary>
    [JsonPropertyName("value")]
    public string? Value { get; set; }
}
