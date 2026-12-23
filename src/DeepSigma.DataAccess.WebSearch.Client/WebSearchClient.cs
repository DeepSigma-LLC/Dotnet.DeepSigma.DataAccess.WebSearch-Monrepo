using System.Runtime.CompilerServices;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace DeepSigma.DataAccess.WebSearch.Client;

/// <summary>
/// Turns a search query into extracted page content: searches with an <see cref="IWebSearchProvider"/>,
/// fetches every hit's page in parallel with an <see cref="IPageFetcher"/>, and extracts it with an
/// <see cref="IContentExtractor"/>.
/// </summary>
/// <remarks>
/// <para>
/// Any provider works: SearXNG, Brave, SerpApi, or a <see cref="FallbackSearchProvider"/> /
/// <see cref="MergedSearchProvider"/> combining several.
/// </para>
/// <para>
/// If the search itself fails, the provider's <see cref="WebSearchException"/> propagates. A page that fails to
/// fetch or extract does not stop the others; it becomes a <see cref="PageFailure"/> in the results.
/// </para>
/// </remarks>
/// <param name="provider">The search provider.</param>
/// <param name="fetcher">The page fetcher.</param>
/// <param name="extractor">The content extractor.</param>
/// <param name="logger">Optional logger.</param>
public sealed class WebSearchClient(
    IWebSearchProvider provider,
    IPageFetcher fetcher,
    IContentExtractor extractor,
    ILogger<WebSearchClient>? logger = null)
{
    private readonly IWebSearchProvider _provider = provider ?? throw new ArgumentNullException(nameof(provider));
    private readonly IPageFetcher _fetcher = fetcher ?? throw new ArgumentNullException(nameof(fetcher));
    private readonly IContentExtractor _extractor = extractor ?? throw new ArgumentNullException(nameof(extractor));
    private readonly ILogger _logger = logger ?? NullLogger<WebSearchClient>.Instance;

    /// <summary>The default maximum number of pages processed at the same time.</summary>
    public const int DefaultMaxConcurrency = 8;

    /// <summary>The search provider this client uses.</summary>
    public IWebSearchProvider Provider => _provider;

    /// <summary>Searches, then fetches and extracts every hit's page.</summary>
    /// <param name="query">The search terms. Cannot be null or whitespace.</param>
    /// <param name="options">Search options, or <see langword="null"/> for the provider's defaults.</param>
    /// <param name="maxConcurrency">How many pages to process at the same time. Must be greater than zero.</param>
    /// <param name="cancellationToken">Cancels the whole operation.</param>
    /// <returns>The hits and one <see cref="PageResult"/> per hit, in rank order.</returns>
    /// <exception cref="ArgumentException"><paramref name="query"/> is null or whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxConcurrency"/> is zero or negative.</exception>
    /// <exception cref="WebSearchException">The search failed.</exception>
    public async Task<WebSearchResponse> SearchAndExtractAsync(
        string query,
        WebSearchOptions? options = null,
        int maxConcurrency = DefaultMaxConcurrency,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxConcurrency);

        var hits = await SearchAsync(query, options, cancellationToken).ConfigureAwait(false);

        using var gate = new SemaphoreSlim(maxConcurrency);
        PageResult[] pages = await Task.WhenAll(hits.Select(hit => ProcessThrottledAsync(hit, gate, cancellationToken)))
            .ConfigureAwait(false);

        return new WebSearchResponse(query, _provider.Name, hits, pages);
    }

    /// <summary>
    /// Searches, then yields each hit's <see cref="PageResult"/> as soon as it is ready (completion order,
    /// not rank order). Use <see cref="PageResult.Hit"/>'s <see cref="SearchHit.Rank"/> to restore rank order.
    /// </summary>
    /// <param name="query">The search terms. Cannot be null or whitespace.</param>
    /// <param name="options">Search options, or <see langword="null"/> for the provider's defaults.</param>
    /// <param name="maxConcurrency">How many pages to process at the same time. Must be greater than zero.</param>
    /// <param name="cancellationToken">Cancels the whole operation.</param>
    /// <exception cref="ArgumentException"><paramref name="query"/> is null or whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxConcurrency"/> is zero or negative.</exception>
    /// <exception cref="WebSearchException">The search failed (thrown on first enumeration).</exception>
    public async IAsyncEnumerable<PageResult> SearchAndExtractStreamingAsync(
        string query,
        WebSearchOptions? options = null,
        int maxConcurrency = DefaultMaxConcurrency,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxConcurrency);

        var hits = await SearchAsync(query, options, cancellationToken).ConfigureAwait(false);

        using var gate = new SemaphoreSlim(maxConcurrency);
        var tasks = hits.Select(hit => ProcessThrottledAsync(hit, gate, cancellationToken));
        await foreach (var finished in Task.WhenEach(tasks).WithCancellation(cancellationToken).ConfigureAwait(false))
            yield return await finished.ConfigureAwait(false);
    }

    /// <summary>Fetches and extracts a single hit's page.</summary>
    /// <param name="hit">The hit to process.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>An <see cref="ExtractedPage"/>, or a <see cref="PageFailure"/> if fetching or extracting failed.</returns>
    public async Task<PageResult> ExtractAsync(SearchHit hit, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(hit);
        try
        {
            var page = await _fetcher.FetchAsync(hit, cancellationToken).ConfigureAwait(false);
            var content = await _extractor.ExtractAsync(page, cancellationToken).ConfigureAwait(false);
            _logger.LogDebug("Extracted {Length} characters from {Url}", content.MainText.Length, hit.Url);
            return new ExtractedPage(hit, content);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Failed to process {Url}", hit.Url);
            return new PageFailure(hit, ex);
        }
    }

    private async Task<IReadOnlyList<SearchHit>> SearchAsync(string query, WebSearchOptions? options, CancellationToken cancellationToken)
    {
        var hits = await _provider.SearchAsync(query, options, cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("{Provider} returned {Count} hits for {Query}", _provider.Name, hits.Count, query);
        return hits;
    }

    private async Task<PageResult> ProcessThrottledAsync(SearchHit hit, SemaphoreSlim gate, CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await ExtractAsync(hit, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }
    }
}
