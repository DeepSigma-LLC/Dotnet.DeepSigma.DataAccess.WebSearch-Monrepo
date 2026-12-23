namespace DeepSigma.DataAccess.WebSearch.Abstraction;

/// <summary>
/// Downloads a web page's HTML, e.g. over plain HTTP or through a headless browser.
/// </summary>
public interface IPageFetcher
{
    /// <summary>Fetches the page at <paramref name="url"/>.</summary>
    /// <param name="url">The absolute http(s) URL to fetch.</param>
    /// <param name="cancellationToken">Cancels the fetch.</param>
    /// <returns>The fetched page.</returns>
    /// <remarks>
    /// Implementations throw when the page cannot be fetched (HTTP error, network failure, timeout, ...);
    /// see the implementation for its exception types.
    /// </remarks>
    Task<FetchedPage> FetchAsync(Uri url, CancellationToken cancellationToken = default);
}

/// <summary>Convenience overloads for <see cref="IPageFetcher"/>.</summary>
public static class PageFetcherExtensions
{
    extension(IPageFetcher fetcher)
    {
        /// <summary>Fetches the page at <paramref name="url"/>.</summary>
        /// <param name="url">An absolute http(s) URL.</param>
        /// <param name="cancellationToken">Cancels the fetch.</param>
        /// <exception cref="ArgumentException"><paramref name="url"/> is not an absolute URL.</exception>
        public Task<FetchedPage> FetchAsync(string url, CancellationToken cancellationToken = default) =>
            Uri.TryCreate(url, UriKind.Absolute, out var uri)
                ? fetcher.FetchAsync(uri, cancellationToken)
                : throw new ArgumentException($"'{url}' is not an absolute URL.", nameof(url));

        /// <summary>Fetches the page a search hit points to.</summary>
        /// <param name="hit">The search hit whose <see cref="SearchHit.Url"/> to fetch.</param>
        /// <param name="cancellationToken">Cancels the fetch.</param>
        public Task<FetchedPage> FetchAsync(SearchHit hit, CancellationToken cancellationToken = default) =>
            fetcher.FetchAsync(hit.Url, cancellationToken);
    }
}
