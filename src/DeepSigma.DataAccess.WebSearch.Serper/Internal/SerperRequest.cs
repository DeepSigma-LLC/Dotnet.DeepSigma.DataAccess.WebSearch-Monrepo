using System.Text.Json.Serialization;
using DeepSigma.DataAccess.WebSearch.Abstraction;

namespace DeepSigma.DataAccess.WebSearch.Serper.Internal;

/// <summary>The JSON body of a Serper request. Null fields are not sent.</summary>
internal sealed record SerperRequest
{
    [JsonPropertyName("q")]
    public required string Q { get; init; }

    [JsonPropertyName("gl"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Gl { get; init; }

    [JsonPropertyName("hl"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Hl { get; init; }

    [JsonPropertyName("location"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Location { get; init; }

    [JsonPropertyName("num"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Num { get; init; }

    [JsonPropertyName("page"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Page { get; init; }

    [JsonPropertyName("tbs"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Tbs { get; init; }

    [JsonPropertyName("autocorrect"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Autocorrect { get; init; }

    /// <summary>
    /// Maps a query and options onto a request body. <paramref name="paged"/> is <see langword="false"/> for endpoints
    /// without results pages (autocomplete), which then get only <c>q</c>, <c>gl</c>, <c>hl</c> and <c>location</c>.
    /// </summary>
    internal static SerperRequest From(string query, WebSearchOptions? options, bool paged = true)
    {
        options ??= new WebSearchOptions();
        var serper = options as SerperSearchOptions;

        var request = new SerperRequest
        {
            Q = query.Trim(),
            Gl = Normalize(options.Country),
            Hl = Normalize(options.Language),
            Location = string.IsNullOrWhiteSpace(serper?.Location) ? null : serper.Location.Trim(),
        };
        if (!paged)
            return request;

        return request with
        {
            Num = RoundUpPageSize(options.ResultsPerPage),
            Page = options.Page > 1 ? options.Page : null,
            Tbs = !string.IsNullOrWhiteSpace(serper?.Tbs) ? serper.Tbs.Trim()
                : serper?.Freshness is { } freshness ? freshness.SerperCode
                : options.TimeRange?.SerperCode,
            Autocorrect = serper?.Autocorrect,
        };
    }

    /// <summary>The smallest Serper page size that holds <paramref name="size"/> results, or <see langword="null"/> when unset.</summary>
    internal static int? RoundUpPageSize(int? size)
    {
        if (size is not { } wanted)
            return null;
        foreach (var allowed in SerperSearchOptions.AllowedPageSizes)
            if (allowed >= wanted)
                return allowed;
        return SerperSearchOptions.AllowedPageSizes[^1];
    }

    private static string? Normalize(string? code) =>
        string.IsNullOrWhiteSpace(code) ? null : code.Trim().ToLowerInvariant();
}
