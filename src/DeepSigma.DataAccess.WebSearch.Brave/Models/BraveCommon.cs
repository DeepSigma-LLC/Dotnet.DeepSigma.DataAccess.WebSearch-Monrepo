using System.Text.Json.Serialization;

namespace DeepSigma.DataAccess.WebSearch.Brave;

/// <summary>Parts of a result URL, for display (Brave's <c>meta_url</c>).</summary>
public sealed record BraveMetaUrl
{
    /// <summary>The URL scheme, e.g. <c>https</c>.</summary>
    [JsonPropertyName("scheme")] public string? Scheme { get; init; }

    /// <summary>The network location, e.g. <c>en.wikipedia.org</c>.</summary>
    [JsonPropertyName("netloc")] public string? Netloc { get; init; }

    /// <summary>The host name, e.g. <c>en.wikipedia.org</c>.</summary>
    [JsonPropertyName("hostname")] public string? Hostname { get; init; }

    /// <summary>A URL of the site's favicon (proxied by Brave).</summary>
    [JsonPropertyName("favicon")] public string? Favicon { get; init; }

    /// <summary>A display form of the path, e.g. <c>› wiki › Brave_(web_browser)</c>.</summary>
    [JsonPropertyName("path")] public string? Path { get; init; }
}

/// <summary>A result thumbnail (Brave's <c>thumbnail</c>).</summary>
public sealed record BraveThumbnail
{
    /// <summary>The thumbnail URL, served by Brave's image proxy.</summary>
    [JsonPropertyName("src")] public string? Src { get; init; }

    /// <summary>The original image URL.</summary>
    [JsonPropertyName("original")] public string? Original { get; init; }

    /// <summary>Alternative text for the image.</summary>
    [JsonPropertyName("alt")] public string? Alt { get; init; }

    /// <summary>The image height in pixels.</summary>
    [JsonPropertyName("height")] public int? Height { get; init; }

    /// <summary>The image width in pixels.</summary>
    [JsonPropertyName("width")] public int? Width { get; init; }

    /// <summary>Whether the image is a site logo.</summary>
    [JsonPropertyName("logo")] public bool? Logo { get; init; }
}

/// <summary>The source or author a result came from (Brave's <c>profile</c>).</summary>
public sealed record BraveProfile
{
    /// <summary>The short name, e.g. <c>Wikipedia</c>.</summary>
    [JsonPropertyName("name")] public string? Name { get; init; }

    /// <summary>The profile URL.</summary>
    [JsonPropertyName("url")] public string? Url { get; init; }

    /// <summary>The long name.</summary>
    [JsonPropertyName("long_name")] public string? LongName { get; init; }

    /// <summary>A profile image URL.</summary>
    [JsonPropertyName("img")] public string? Img { get; init; }
}

/// <summary>The language detected for a query (Brave's <c>query.language</c>).</summary>
public sealed record BraveQueryLanguage
{
    /// <summary>The main language code, e.g. <c>en</c>.</summary>
    [JsonPropertyName("main")] public string? Main { get; init; }
}

/// <summary>Information about the query Brave ran (Brave's <c>query</c>).</summary>
public sealed record BraveQuery
{
    /// <summary>The query as sent.</summary>
    [JsonPropertyName("original")] public string? Original { get; init; }

    /// <summary>The spell-corrected query Brave actually searched for, when it corrected it.</summary>
    [JsonPropertyName("altered")] public string? Altered { get; init; }

    /// <summary>The query after cleaning (operators removed, etc.).</summary>
    [JsonPropertyName("cleaned")] public string? Cleaned { get; init; }

    /// <summary>Whether spellcheck was disabled for this query.</summary>
    [JsonPropertyName("spellcheck_off")] public bool? SpellcheckOff { get; init; }

    /// <summary>Whether strict safe search hid some results.</summary>
    [JsonPropertyName("show_strict_warning")] public bool? ShowStrictWarning { get; init; }

    /// <summary>Whether the query looks like a navigation to a specific site.</summary>
    [JsonPropertyName("is_navigational")] public bool? IsNavigational { get; init; }

    /// <summary>Whether the query has local intent.</summary>
    [JsonPropertyName("is_geolocal")] public bool? IsGeolocal { get; init; }

    /// <summary>Whether the query is about breaking news.</summary>
    [JsonPropertyName("is_news_breaking")] public bool? IsNewsBreaking { get; init; }

    /// <summary>Whether the query is trending.</summary>
    [JsonPropertyName("is_trending")] public bool? IsTrending { get; init; }

    /// <summary>The country the results are for.</summary>
    [JsonPropertyName("country")] public string? Country { get; init; }

    /// <summary>The detected query language.</summary>
    [JsonPropertyName("language")] public BraveQueryLanguage? Language { get; init; }

    /// <summary>Whether more results are available on later pages (web search only).</summary>
    [JsonPropertyName("more_results_available")] public bool? MoreResultsAvailable { get; init; }

    /// <summary>Related queries, when Brave suggests any.</summary>
    [JsonPropertyName("related_queries")] public List<string>? RelatedQueries { get; init; }
}

/// <summary>Extra flags on a news, video or image search response (Brave's <c>extra</c>).</summary>
public sealed record BraveExtra
{
    /// <summary>Whether the results might contain offensive content.</summary>
    [JsonPropertyName("might_be_offensive")] public bool? MightBeOffensive { get; init; }
}
