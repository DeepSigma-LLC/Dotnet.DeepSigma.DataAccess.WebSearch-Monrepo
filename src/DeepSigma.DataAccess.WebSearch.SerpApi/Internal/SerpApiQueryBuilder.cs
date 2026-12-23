using DeepSigma.DataAccess.WebSearch.Abstraction;

namespace DeepSigma.DataAccess.WebSearch.SerpApi.Internal;

/// <summary>
/// Maps a query and <see cref="WebSearchOptions"/> onto SerpApi Search API parameters.
/// </summary>
internal static class SerpApiQueryBuilder
{
    /// <summary>Google's page size when <c>num</c> is not sent.</summary>
    internal const int DefaultPageSize = 10;

    /// <summary>The engine a search will use: <see cref="SerpApiSearchOptions.Engine"/>, or <c>google</c>.</summary>
    internal static string EngineOf(WebSearchOptions? options) =>
        (options as SerpApiSearchOptions)?.Engine ?? SerpApiSearchOptions.DefaultEngine;

    /// <summary>
    /// Adds <c>engine</c>, <c>q</c> and the parameters for <paramref name="options"/> to <paramref name="url"/>.
    /// Parameters are sent only when set; <c>start</c> only for pages after the first.
    /// </summary>
    /// <param name="url">The builder to add to.</param>
    /// <param name="query">The search terms.</param>
    /// <param name="options">The options, or <see langword="null"/> for SerpApi's defaults.</param>
    /// <param name="engineOverride">Forces this engine instead of <see cref="SerpApiSearchOptions.Engine"/>.</param>
    internal static SerpApiUrlBuilder Apply(SerpApiUrlBuilder url, string query, WebSearchOptions? options, string? engineOverride = null)
    {
        options ??= new WebSearchOptions();
        var serpApi = options as SerpApiSearchOptions;
        var engine = engineOverride ?? EngineOf(options);

        url.Add("engine", engine).Add("q", query);

        var pageSize = options.ResultsPerPage ?? DefaultPageSize;
        url.Add("num", options.ResultsPerPage);
        if (options.Page > 1)
            url.Add("start", (options.Page - 1) * pageSize);

        url.Add("hl", Normalize(options.Language));
        url.Add("gl", Normalize(options.Country));
        url.Add("safe", options.SafeSearch?.SerpApiCode);

        if (options.TimeRange is { } range && string.Equals(engine, SerpApiSearchOptions.DefaultEngine, StringComparison.OrdinalIgnoreCase))
            url.Add("tbs", range.SerpApiCode);

        if (serpApi is not null)
        {
            url.Add("location", serpApi.Location?.Trim());
            url.Add("device", serpApi.Device?.SerpApiCode);
            url.Add("no_cache", serpApi.NoCache);
            url.Add("google_domain", serpApi.GoogleDomain?.Trim());
            url.AddRange(serpApi.AdditionalParameters);
        }

        return url;
    }

    private static string? Normalize(string? code) =>
        string.IsNullOrWhiteSpace(code) ? null : code.Trim().ToLowerInvariant();
}
