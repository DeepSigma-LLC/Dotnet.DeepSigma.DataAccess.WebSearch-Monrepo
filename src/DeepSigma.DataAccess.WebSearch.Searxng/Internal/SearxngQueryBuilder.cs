using System.Globalization;
using DeepSigma.DataAccess.WebSearch.Abstraction;

namespace DeepSigma.DataAccess.WebSearch.Searxng.Internal;

/// <summary>
/// Builds the percent-encoded SearXNG query string for a query and <see cref="WebSearchOptions"/>.
/// </summary>
internal static class SearxngQueryBuilder
{
    /// <summary>
    /// Returns e.g. <c>q=hello%20world&amp;format=json&amp;pageno=2&amp;language=en-US</c>.
    /// <c>format=json</c> is always present; <c>pageno</c> is sent only for pages after the first;
    /// other parameters are sent only when set. SearXNG-only settings are read when
    /// <paramref name="options"/> is a <see cref="SearxngSearchOptions"/>.
    /// </summary>
    internal static string Build(string query, WebSearchOptions? options)
    {
        options ??= new WebSearchOptions();

        List<string> parts = [$"q={Uri.EscapeDataString(query)}", "format=json"];

        if (options.Page > 1)
            parts.Add($"pageno={options.Page.ToString(CultureInfo.InvariantCulture)}");

        if (LanguageCode(options) is { } language)
            parts.Add($"language={Uri.EscapeDataString(language)}");

        if (options.TimeRange is { } range)
            parts.Add($"time_range={range.SearxngCode}");

        if (options.SafeSearch is { } safeSearch)
            parts.Add($"safesearch={safeSearch.SearxngCode}");

        if (options is SearxngSearchOptions searxng)
        {
            if (searxng.Categories is { Count: > 0 } categories)
                parts.Add($"categories={Uri.EscapeDataString(string.Join(",", categories))}");

            if (searxng.Engines is { Count: > 0 } engines)
                parts.Add($"engines={Uri.EscapeDataString(string.Join(",", engines))}");
        }

        return string.Join("&", parts);
    }

    /// <summary>
    /// SearXNG takes one <c>language</c> value: <c>en</c>, or <c>en-US</c> to also bias by region.
    /// A country without a language is ignored, because SearXNG needs a language to attach the region to.
    /// </summary>
    private static string? LanguageCode(WebSearchOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.Language))
            return null;

        var language = options.Language.Trim();
        return string.IsNullOrWhiteSpace(options.Country)
            ? language
            : $"{language}-{options.Country.Trim().ToUpperInvariant()}";
    }
}
