using System.Net;
using Microsoft.Playwright;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.ContentExtraction.Exceptions;

namespace DeepSigma.DataAccess.WebSearch.ContentExtraction.Fetchers;

/// <summary>
/// Fetches JavaScript-heavy pages by launching a headless Chromium browser via Playwright
/// and waiting for network activity to settle before capturing the final HTML.
/// <para>
/// <b>Prerequisites:</b> call <c>playwright install chromium</c> on the host before use.
/// See https://playwright.dev/dotnet/docs/intro for setup instructions.
/// </para>
/// </summary>
public sealed class PlaywrightWebPageFetcher : IPageFetcher, IAsyncDisposable
{
    private readonly WebPageFetcherOptions _options;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private IPlaywright? _playwright;
    private IBrowser? _browser;

    /// <param name="options">
    /// Optional fetcher options. When omitted a default instance is used.
    /// </param>
    public PlaywrightWebPageFetcher(WebPageFetcherOptions? options = null)
    {
        _options = options ?? new WebPageFetcherOptions();
    }

    /// <inheritdoc/>
    public async Task<FetchedPage> FetchAsync(Uri url, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(url);
        var browser = await EnsureBrowserAsync(cancellationToken).ConfigureAwait(false);
        var page = await browser.NewPageAsync().ConfigureAwait(false);
        try
        {
            await page.SetExtraHTTPHeadersAsync(
                new Dictionary<string, string> { ["User-Agent"] = _options.UserAgent }).ConfigureAwait(false);

            var response = await page.GotoAsync(url.ToString(), new PageGotoOptions
            {
                WaitUntil = WaitUntilState.NetworkIdle,
                Timeout = (float)_options.Timeout.TotalMilliseconds
            }).ConfigureAwait(false);

            // GotoAsync returns null only for same-document navigations; treat that as 200.
            var status = response is null ? HttpStatusCode.OK : (HttpStatusCode)response.Status;
            if (response is { Ok: false })
                throw new WebPageFetchHttpException(status, attempts: 1, url.ToString());

            var html = await page.ContentAsync().ConfigureAwait(false);
            Uri.TryCreate(page.Url, UriKind.Absolute, out var finalUrl);
            return new FetchedPage(url, html, status, DateTimeOffset.UtcNow)
            {
                ContentType = "text/html",
                FinalUrl = finalUrl is not null && finalUrl != url ? finalUrl : null,
            };
        }
        finally
        {
            await page.CloseAsync().ConfigureAwait(false);
        }
    }

    private async Task<IBrowser> EnsureBrowserAsync(CancellationToken ct)
    {
        if (_browser is not null) return _browser;

        await _initLock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (_browser is not null) return _browser;
            _playwright = await Playwright.CreateAsync().ConfigureAwait(false);
            _browser = await _playwright.Chromium.LaunchAsync(
                new BrowserTypeLaunchOptions { Headless = true }).ConfigureAwait(false);
            return _browser;
        }
        finally
        {
            _initLock.Release();
        }
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        if (_browser is not null)
            await _browser.DisposeAsync().ConfigureAwait(false);

        _playwright?.Dispose();
        _initLock.Dispose();
    }
}
