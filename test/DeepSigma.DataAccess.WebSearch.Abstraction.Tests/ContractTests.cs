using System.Net;

namespace DeepSigma.DataAccess.WebSearch.Abstraction.Tests;

public class PageFetcherExtensionsTests
{
    private sealed class RecordingFetcher : IPageFetcher
    {
        public Uri? Requested { get; private set; }

        public Task<FetchedPage> FetchAsync(Uri url, CancellationToken cancellationToken = default)
        {
            Requested = url;
            return Task.FromResult(new FetchedPage(url, "<html/>", HttpStatusCode.OK, DateTimeOffset.UtcNow));
        }
    }

    [Fact]
    public async Task FetchAsync_String_ParsesTheUrl()
    {
        var fetcher = new RecordingFetcher();

        await fetcher.FetchAsync("https://example.com/a", TestContext.Current.CancellationToken);

        Assert.Equal(new Uri("https://example.com/a"), fetcher.Requested);
    }

    [Fact]
    public void FetchAsync_String_RejectsRelativeUrls()
    {
        var fetcher = new RecordingFetcher();

        Assert.Throws<ArgumentException>(() => { _ = fetcher.FetchAsync("not a url", TestContext.Current.CancellationToken); });
    }

    [Fact]
    public async Task FetchAsync_Hit_FetchesTheHitsUrl()
    {
        var fetcher = new RecordingFetcher();

        await fetcher.FetchAsync(new SearchHit("https://example.com/b", null, null, "test"), TestContext.Current.CancellationToken);

        Assert.Equal(new Uri("https://example.com/b"), fetcher.Requested);
    }
}

public class WebSearchExceptionTests
{
    /// <summary>
    /// Compiles only because <see cref="WebSearchException"/> is a closed hierarchy: no default arm is needed.
    /// If a new failure kind is added, this switch stops being exhaustive and the build warns.
    /// </summary>
    private static string Kind(WebSearchException error) => error switch
    {
        ProviderUnavailableException => "unavailable",
        AuthenticationFailedException => "auth",
        RateLimitedException => "rate-limited",
        QuotaExceededException => "quota",
        InvalidSearchRequestException => "invalid",
        ProviderConfigurationException => "configuration",
        ProviderResponseException => "response",
    };

    public static TheoryData<WebSearchException, string> Cases => new()
    {
        { new ProviderUnavailableException("p", "m"), "unavailable" },
        { new AuthenticationFailedException("p", "m"), "auth" },
        { new RateLimitedException("p", "m"), "rate-limited" },
        { new QuotaExceededException("p", "m"), "quota" },
        { new InvalidSearchRequestException("p", "m"), "invalid" },
        { new ProviderConfigurationException("p", "m"), "configuration" },
        { new ProviderResponseException("p", "m"), "response" },
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void EveryKind_IsHandledByAnExhaustiveSwitch(WebSearchException error, string expected)
    {
        Assert.Equal(expected, Kind(error));
    }

    [Fact]
    public void Exceptions_CarryProviderMessageAndInner()
    {
        var inner = new HttpRequestException("boom");
        var ex = new ProviderUnavailableException("brave", "Brave is down", inner);

        Assert.Equal("brave", ex.Provider);
        Assert.Equal("Brave is down", ex.Message);
        Assert.Same(inner, ex.InnerException);
    }

    [Fact]
    public void RateLimited_CarriesRetryAfter()
    {
        Assert.Equal(TimeSpan.FromSeconds(5), new RateLimitedException("p", "m", TimeSpan.FromSeconds(5)).RetryAfter);
        Assert.Null(new RateLimitedException("p", "m").RetryAfter);
    }
}
