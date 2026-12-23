using System.Globalization;
using System.Text.Json.Serialization;

namespace DeepSigma.DataAccess.WebSearch.Tavily.Internal;

/// <summary>The JSON body of <c>POST /search</c>. Null members are omitted.</summary>
internal sealed class SearchBody
{
    [JsonPropertyName("query")] public required string Query { get; init; }
    [JsonPropertyName("search_depth")] public string? SearchDepth { get; init; }
    [JsonPropertyName("chunks_per_source")] public int? ChunksPerSource { get; init; }
    [JsonPropertyName("max_results")] public int? MaxResults { get; init; }
    [JsonPropertyName("topic")] public string? Topic { get; init; }
    [JsonPropertyName("time_range")] public string? TimeRange { get; init; }
    [JsonPropertyName("start_date")] public string? StartDate { get; init; }
    [JsonPropertyName("end_date")] public string? EndDate { get; init; }
    [JsonPropertyName("include_published_date")] public bool? IncludePublishedDate { get; init; }
    [JsonPropertyName("filter_by_published_date")] public bool? FilterByPublishedDate { get; init; }
    [JsonPropertyName("max_age_hours")] public int? MaxAgeHours { get; init; }
    [JsonPropertyName("include_answer")] public string? IncludeAnswer { get; init; }
    [JsonPropertyName("include_raw_content")] public string? IncludeRawContent { get; init; }
    [JsonPropertyName("include_images")] public bool? IncludeImages { get; init; }
    [JsonPropertyName("include_image_descriptions")] public bool? IncludeImageDescriptions { get; init; }
    [JsonPropertyName("include_favicon")] public bool? IncludeFavicon { get; init; }
    [JsonPropertyName("include_domains")] public IReadOnlyList<string>? IncludeDomains { get; init; }
    [JsonPropertyName("exclude_domains")] public IReadOnlyList<string>? ExcludeDomains { get; init; }
    [JsonPropertyName("include_domains_mode")] public string? IncludeDomainsMode { get; init; }
    [JsonPropertyName("country")] public string? Country { get; init; }
    [JsonPropertyName("language")] public string? Language { get; init; }
    [JsonPropertyName("filter_by_language")] public bool? FilterByLanguage { get; init; }
    [JsonPropertyName("auto_parameters")] public bool? AutoParameters { get; init; }
    [JsonPropertyName("exact_match")] public bool? ExactMatch { get; init; }
    [JsonPropertyName("include_usage")] public bool? IncludeUsage { get; init; }
    [JsonPropertyName("safe_search")] public bool? SafeSearch { get; init; }

    internal static SearchBody From(TavilySearchRequest r) => new()
    {
        Query = r.Query,
        SearchDepth = r.SearchDepth?.WireCode,
        ChunksPerSource = r.ChunksPerSource,
        MaxResults = r.MaxResults,
        Topic = r.Topic?.WireCode,
        TimeRange = r.TimeRange?.TavilyCode,
        StartDate = Date(r.StartDate),
        EndDate = Date(r.EndDate),
        IncludePublishedDate = r.IncludePublishedDate,
        FilterByPublishedDate = r.FilterByPublishedDate,
        MaxAgeHours = r.MaxAgeHours,
        IncludeAnswer = r.IncludeAnswer?.WireCode,
        IncludeRawContent = r.IncludeRawContent?.WireCode,
        IncludeImages = r.IncludeImages,
        IncludeImageDescriptions = r.IncludeImageDescriptions,
        IncludeFavicon = r.IncludeFavicon,
        IncludeDomains = NullIfEmpty(r.IncludeDomains),
        ExcludeDomains = NullIfEmpty(r.ExcludeDomains),
        IncludeDomainsMode = r.IncludeDomainsMode?.WireCode,
        Country = Text(r.Country)?.ToLowerInvariant(),
        Language = Text(r.Language),
        FilterByLanguage = r.FilterByLanguage,
        AutoParameters = r.AutoParameters,
        ExactMatch = r.ExactMatch,
        IncludeUsage = r.IncludeUsage,
        SafeSearch = r.SafeSearch,
    };

    internal static string? Date(DateOnly? date) => date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    internal static string? Text(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    internal static IReadOnlyList<string>? NullIfEmpty(IReadOnlyList<string>? values) =>
        values is null ? null : values.Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v.Trim()).ToList() is { Count: > 0 } list ? list : null;
}

/// <summary>The JSON body of <c>POST /extract</c>. Null members are omitted.</summary>
internal sealed class ExtractBody
{
    [JsonPropertyName("urls")] public required IReadOnlyList<string> Urls { get; init; }
    [JsonPropertyName("query")] public string? Query { get; init; }
    [JsonPropertyName("chunks_per_source")] public int? ChunksPerSource { get; init; }
    [JsonPropertyName("extract_depth")] public string? ExtractDepth { get; init; }
    [JsonPropertyName("include_images")] public bool? IncludeImages { get; init; }
    [JsonPropertyName("include_favicon")] public bool? IncludeFavicon { get; init; }
    [JsonPropertyName("include_published_date")] public bool? IncludePublishedDate { get; init; }
    [JsonPropertyName("format")] public string? Format { get; init; }
    [JsonPropertyName("timeout")] public double? Timeout { get; init; }
    [JsonPropertyName("include_usage")] public bool? IncludeUsage { get; init; }

    internal static ExtractBody From(TavilyExtractRequest r) => new()
    {
        Urls = [.. r.Urls.Select(u => u.Trim())],
        Query = SearchBody.Text(r.Query),
        ChunksPerSource = r.ChunksPerSource,
        ExtractDepth = r.ExtractDepth?.WireCode,
        IncludeImages = r.IncludeImages,
        IncludeFavicon = r.IncludeFavicon,
        IncludePublishedDate = r.IncludePublishedDate,
        Format = r.Format?.WireCode,
        Timeout = r.Timeout?.TotalSeconds,
        IncludeUsage = r.IncludeUsage,
    };
}

/// <summary>The JSON body of <c>POST /map</c> and <c>POST /crawl</c>. Null members are omitted.</summary>
internal sealed class SiteBody
{
    [JsonPropertyName("url")] public required string Url { get; init; }
    [JsonPropertyName("instructions")] public string? Instructions { get; init; }
    [JsonPropertyName("chunks_per_source")] public int? ChunksPerSource { get; init; }
    [JsonPropertyName("max_depth")] public int? MaxDepth { get; init; }
    [JsonPropertyName("max_breadth")] public int? MaxBreadth { get; init; }
    [JsonPropertyName("limit")] public int? Limit { get; init; }
    [JsonPropertyName("select_paths")] public IReadOnlyList<string>? SelectPaths { get; init; }
    [JsonPropertyName("select_domains")] public IReadOnlyList<string>? SelectDomains { get; init; }
    [JsonPropertyName("exclude_paths")] public IReadOnlyList<string>? ExcludePaths { get; init; }
    [JsonPropertyName("exclude_domains")] public IReadOnlyList<string>? ExcludeDomains { get; init; }
    [JsonPropertyName("allow_external")] public bool? AllowExternal { get; init; }
    [JsonPropertyName("include_images")] public bool? IncludeImages { get; init; }
    [JsonPropertyName("extract_depth")] public string? ExtractDepth { get; init; }
    [JsonPropertyName("format")] public string? Format { get; init; }
    [JsonPropertyName("include_favicon")] public bool? IncludeFavicon { get; init; }
    [JsonPropertyName("timeout")] public double? Timeout { get; init; }
    [JsonPropertyName("include_usage")] public bool? IncludeUsage { get; init; }

    internal static SiteBody From(TavilySiteRequest r)
    {
        var crawl = r as TavilyCrawlRequest;
        return new()
        {
            Url = r.Url,
            Instructions = SearchBody.Text(r.Instructions),
            ChunksPerSource = crawl?.ChunksPerSource,
            MaxDepth = r.MaxDepth,
            MaxBreadth = r.MaxBreadth,
            Limit = r.Limit,
            SelectPaths = SearchBody.NullIfEmpty(r.SelectPaths),
            SelectDomains = SearchBody.NullIfEmpty(r.SelectDomains),
            ExcludePaths = SearchBody.NullIfEmpty(r.ExcludePaths),
            ExcludeDomains = SearchBody.NullIfEmpty(r.ExcludeDomains),
            AllowExternal = r.AllowExternal,
            IncludeImages = crawl?.IncludeImages,
            ExtractDepth = crawl?.ExtractDepth?.WireCode,
            Format = crawl?.Format?.WireCode,
            IncludeFavicon = crawl?.IncludeFavicon,
            Timeout = r.Timeout?.TotalSeconds,
            IncludeUsage = r.IncludeUsage,
        };
    }
}
