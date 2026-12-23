using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.SerpApi.Internal;

namespace DeepSigma.DataAccess.WebSearch.SerpApi;

/// <summary>
/// <see cref="IWebSearchProvider"/> backed by SerpApi, so SerpApi can be swapped with any other provider.
/// </summary>
/// <remarks>
/// <para>
/// Searches the engine in <see cref="SerpApiSearchOptions.Engine"/> (default <c>google</c>) and returns its organic
/// results. See <see cref="SerpApiSearchOptions"/> for how the shared options map to SerpApi parameters.
/// </para>
/// <para>
/// Each hit has <see cref="SearchHit.Provider"/> <c>serpapi</c>, <see cref="SearchHit.Engine"/> set to the SerpApi
/// engine, <see cref="SearchHit.Rank"/> from <c>position</c>, and <see cref="SearchHit.PublishedAt"/> parsed from
/// <c>date</c> when it is recognizable. Other SerpApi fields (<c>source</c>, <c>favicon</c>, <c>redirect_link</c>,
/// <c>date</c>, <c>snippet_highlighted_words</c>, <c>cached_page_link</c>, ...) are in <see cref="SearchHit.AdditionalData"/>.
/// </para>
/// </remarks>
/// <param name="client">The SerpApi client to search with.</param>
public sealed class SerpApiSearchProvider(SerpApiAPI client) : IWebSearchProvider
{
    private readonly SerpApiAPI _client = client ?? throw new ArgumentNullException(nameof(client));

    /// <summary>Creates a provider with a standalone <see cref="SerpApiAPI"/>.</summary>
    /// <param name="apiKey">Your SerpApi key.</param>
    /// <param name="options">Other settings, or <see langword="null"/> for the defaults.</param>
    public SerpApiSearchProvider(string apiKey, SerpApiOptions? options = null) : this(new SerpApiAPI(apiKey, options))
    {
    }

    /// <inheritdoc/>
    public string Name => SerpApiAPI.ProviderName;

    /// <inheritdoc/>
    public async Task<IReadOnlyList<SearchHit>> SearchAsync(string query, WebSearchOptions? options = null, CancellationToken cancellationToken = default)
    {
        var response = await _client.Search.GetSearch(query, options, cancellationToken).ConfigureAwait(false);
        return ToHits(response, SerpApiQueryBuilder.EngineOf(options), DateTimeOffset.UtcNow);
    }

    internal static IReadOnlyList<SearchHit> ToHits(SerpApiSearchResponse? response, string engine, DateTimeOffset now)
    {
        if (response is null)
            return [];

        return [.. response.OrganicResults
            .Where(r => !string.IsNullOrWhiteSpace(r.Link))
            .Select((r, index) => ToHit(r, engine, fallbackRank: index + 1, now))];
    }

    internal static SearchHit ToHit(OrganicResult result, string engine, int fallbackRank, DateTimeOffset now)
    {
        Dictionary<string, object?> data = [];
        AddIfSet(data, "source", result.Source);
        AddIfSet(data, "date", result.Date);
        AddIfSet(data, "favicon", result.Favicon);
        AddIfSet(data, "redirect_link", result.RedirectLink);
        AddIfSet(data, "cached_page_link", result.CachedPageLink);
        AddIfSet(data, "related_pages_link", result.RelatedPagesLink);
        if (result.SnippetHighlightedWords is { Count: > 0 } words)
            data["snippet_highlighted_words"] = words.AsReadOnly();
        if (result.Sitelinks is { } sitelinks)
            data["sitelinks"] = sitelinks;

        return new SearchHit(result.Link!, string.IsNullOrWhiteSpace(result.Title) ? null : result.Title, result.Snippet, SerpApiAPI.ProviderName)
        {
            Rank = result.Position ?? fallbackRank,
            Engine = engine,
            Engines = [engine],
            PublishedAt = SerpApiDateParser.TryParse(result.Date, now),
            RetrievedAt = now,
            DisplayUrl = result.DisplayedLink,
            Author = result.Author,
            ThumbnailUrl = result.Thumbnail,
            AdditionalData = data,
        };
    }

    private static void AddIfSet(Dictionary<string, object?> data, string key, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            data[key] = value;
    }
}
