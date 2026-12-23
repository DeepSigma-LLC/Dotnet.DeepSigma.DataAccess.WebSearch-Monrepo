using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Brave.Internal;

namespace DeepSigma.DataAccess.WebSearch.Brave;

/// <summary>
/// <see cref="IWebSearchProvider"/> backed by Brave web search, so Brave can be swapped with any other provider.
/// </summary>
/// <remarks>
/// Pass a <see cref="BraveSearchOptions"/> for Brave-only settings; see it for how the shared options map.
/// Each hit carries its 1-based <see cref="SearchHit.Rank"/>, the site name in <see cref="SearchHit.Author"/>, and
/// Brave-only fields (<c>age</c>, <c>page_age</c>, <c>language</c>, <c>family_friendly</c>, <c>extra_snippets</c>, ...)
/// in <see cref="SearchHit.AdditionalData"/>. <see cref="SearchHit.PublishedAt"/> is parsed best-effort from
/// <c>page_age</c> or <c>age</c>.
/// </remarks>
/// <param name="client">The Brave client to search with.</param>
public sealed class BraveSearchProvider(BraveSearchAPI client) : IWebSearchProvider
{
    /// <summary>The highest <see cref="WebSearchOptions.Page"/> Brave can serve (offset 0–9).</summary>
    public const int MaxPage = BraveWebSearchParameters.MaxOffset + 1;

    private readonly BraveSearchAPI _client = client ?? throw new ArgumentNullException(nameof(client));

    /// <summary>Creates a provider with a standalone <see cref="BraveSearchAPI"/>.</summary>
    /// <param name="apiKey">The Brave Search API key.</param>
    /// <param name="options">Other settings, or <see langword="null"/> for the defaults.</param>
    public BraveSearchProvider(string apiKey, BraveOptions? options = null) : this(new BraveSearchAPI(apiKey, options))
    {
    }

    /// <inheritdoc/>
    public string Name => BraveSearchAPI.ProviderName;

    /// <inheritdoc/>
    public async Task<IReadOnlyList<SearchHit>> SearchAsync(string query, WebSearchOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);
        options ??= new WebSearchOptions();
        if (options.Page > MaxPage)
            return [];

        var response = await _client.Web.GetWebSearch(query, ToParameters(options), cancellationToken).ConfigureAwait(false);
        var now = DateTimeOffset.UtcNow;
        return
        [
            .. (response.Web?.Results ?? [])
                .Where(r => !string.IsNullOrWhiteSpace(r.Url))
                .Select((result, index) => ToHit(result, rank: index + 1, now)),
        ];
    }

    /// <summary>Maps shared (and Brave-only) options to native web search parameters.</summary>
    internal static BraveWebSearchParameters ToParameters(WebSearchOptions options)
    {
        var brave = options as BraveSearchOptions;
        return new BraveWebSearchParameters
        {
            Offset = options.Page > 1 ? Math.Min(options.Page - 1, BraveWebSearchParameters.MaxOffset) : null,
            Count = options.ResultsPerPage is { } count ? Math.Min(count, BraveWebSearchParameters.MaxCount) : null,
            SearchLanguage = BraveLanguage.SearchLanguage(options.Language, options.Country),
            Country = BraveLanguage.Country(options.Country),
            SafeSearch = options.SafeSearch,
            Freshness = brave?.Freshness ?? (options.TimeRange is { } range ? BraveFreshness.From(range) : null),
            TextDecorations = brave?.TextDecorations ?? false,
            ResultFilter = brave?.ResultFilter,
            ExtraSnippets = brave?.ExtraSnippets,
            Spellcheck = brave?.Spellcheck,
            Goggles = brave?.Goggles,
            Units = brave?.Units,
            UiLanguage = brave?.UiLanguage,
        };
    }

    internal static SearchHit ToHit(BraveWebResult result, int rank, DateTimeOffset now)
    {
        Dictionary<string, object?> extra = [];
        AddIfSet(extra, "age", result.Age);
        AddIfSet(extra, "page_age", result.PageAge);
        AddIfSet(extra, "page_fetched", result.PageFetched);
        AddIfSet(extra, "language", result.Language);
        AddIfSet(extra, "family_friendly", result.FamilyFriendly);
        AddIfSet(extra, "is_live", result.IsLive);
        AddIfSet(extra, "subtype", result.Subtype);
        AddIfSet(extra, "favicon", result.MetaUrl?.Favicon);
        if (result.ExtraSnippets is { Count: > 0 } snippets)
            extra["extra_snippets"] = snippets.AsReadOnly();

        return new SearchHit(result.Url!, string.IsNullOrWhiteSpace(result.Title) ? null : result.Title, result.Description, BraveSearchAPI.ProviderName)
        {
            Rank = rank,
            PublishedAt = BraveDateParser.Parse(result.PageAge, result.Age, now),
            Category = "web",
            DisplayUrl = DisplayUrl(result.MetaUrl),
            Author = result.Profile?.Name,
            ThumbnailUrl = result.Thumbnail?.Src,
            AdditionalData = extra,
        };
    }

    private static string? DisplayUrl(BraveMetaUrl? meta)
    {
        var host = meta?.Hostname ?? meta?.Netloc;
        if (string.IsNullOrWhiteSpace(host))
            return null;
        return string.IsNullOrWhiteSpace(meta!.Path) ? host : $"{host} {meta.Path.Trim()}";
    }

    private static void AddIfSet(Dictionary<string, object?> data, string key, object? value)
    {
        if (value is not null and not "")
            data[key] = value;
    }
}
