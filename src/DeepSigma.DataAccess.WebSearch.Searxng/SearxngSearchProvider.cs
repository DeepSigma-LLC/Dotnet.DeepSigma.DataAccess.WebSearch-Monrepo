using DeepSigma.DataAccess.WebSearch.Abstraction;

namespace DeepSigma.DataAccess.WebSearch.Searxng;

/// <summary>
/// <see cref="IWebSearchProvider"/> backed by SearXNG, so SearXNG can be swapped with any other provider.
/// </summary>
/// <remarks>
/// Pass a <see cref="SearxngSearchOptions"/> to choose engines or categories. SearXNG has no per-request page
/// size, so <see cref="WebSearchOptions.ResultsPerPage"/> is ignored. Each hit carries the SearXNG score in
/// <see cref="SearchHit.Score"/> and the underlying engine (e.g. <c>bing</c>) in <see cref="SearchHit.Engine"/>.
/// </remarks>
/// <param name="client">The SearXNG client to search with.</param>
public sealed class SearxngSearchProvider(SearxngClient client) : IWebSearchProvider
{
    private readonly SearxngClient _client = client ?? throw new ArgumentNullException(nameof(client));

    /// <summary>Creates a provider with a standalone <see cref="SearxngClient"/>.</summary>
    /// <param name="options">The instance settings. <see cref="SearxngOptions.BaseUri"/> is required.</param>
    public SearxngSearchProvider(SearxngOptions options) : this(new SearxngClient(options))
    {
    }

    /// <inheritdoc/>
    public string Name => SearxngClient.ProviderName;

    /// <inheritdoc/>
    public async Task<IReadOnlyList<SearchHit>> SearchAsync(string query, WebSearchOptions? options = null, CancellationToken cancellationToken = default)
    {
        var response = await _client.SearchAsync(query, options, cancellationToken).ConfigureAwait(false);
        return [.. response.Results.Select((result, index) => ToHit(result, rank: index + 1))];
    }

    internal static SearchHit ToHit(SearxngResult result, int rank) =>
        new(result.Url, string.IsNullOrWhiteSpace(result.Title) ? null : result.Title, result.Snippet, SearxngClient.ProviderName)
        {
            Rank = rank,
            Score = result.Score,
            Engine = result.Engine,
            Engines = result.Engines ?? [],
            PublishedAt = result.PublishedDate,
            Category = result.Category,
            DisplayUrl = result.PrettyUrl,
            Author = result.Author,
            ThumbnailUrl = result.Thumbnail,
            ImageUrl = result.ImageUrl,
            EmbedUrl = result.IframeSrc,
            AdditionalData = result.Template is null
                ? new Dictionary<string, object?>()
                : new Dictionary<string, object?> { ["template"] = result.Template },
        };
}
