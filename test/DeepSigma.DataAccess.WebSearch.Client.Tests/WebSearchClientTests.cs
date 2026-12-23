using DeepSigma.DataAccess.WebSearch.Abstraction;
using Microsoft.Extensions.DependencyInjection;

namespace DeepSigma.DataAccess.WebSearch.Client.Tests;

public class WebSearchClientTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static WebSearchClient Client(IWebSearchProvider provider, FakeFetcher? fetcher = null) =>
        new(provider, fetcher ?? new FakeFetcher(), new FakeExtractor());

    [Fact]
    public async Task SearchAndExtractAsync_ExtractsEveryHit_InRankOrder()
    {
        var client = Client(new FakeProvider("fake", "https://a.example/", "https://b.example/", "https://c.example/"));

        var response = await client.SearchAndExtractAsync("query", cancellationToken: Ct);

        Assert.Equal("query", response.Query);
        Assert.Equal("fake", response.Provider);
        Assert.Equal(3, response.Hits.Count);
        Assert.Equal(["https://a.example/", "https://b.example/", "https://c.example/"], response.Pages.Select(p => p.Hit.Url));
        Assert.All(response.Pages, p => Assert.True(p.Succeeded));
        Assert.Equal("Text of https://a.example/", response.Extracted.First().Content.MainText);
        Assert.Empty(response.Failed);
    }

    [Fact]
    public async Task SearchAndExtractAsync_FailedPage_BecomesPageFailure_OthersStillSucceed()
    {
        var boom = new HttpRequestException("404");
        var fetcher = new FakeFetcher(new() { ["https://b.example/"] = boom });
        var client = Client(new FakeProvider("fake", "https://a.example/", "https://b.example/"), fetcher);

        var response = await client.SearchAndExtractAsync("query", cancellationToken: Ct);

        var failure = Assert.Single(response.Failed);
        Assert.Equal("https://b.example/", failure.Hit.Url);
        Assert.Same(boom, failure.Error);
        Assert.Single(response.Extracted);

        // The union forces both cases to be handled.
        var lines = response.Pages.Select(p => p switch
        {
            ExtractedPage page => $"ok {page.Hit.Url}",
            PageFailure f => $"failed {f.Hit.Url}",
            null => "empty",
        });
        Assert.Equal(["ok https://a.example/", "failed https://b.example/"], lines);
    }

    [Fact]
    public async Task SearchAndExtractAsync_SearchFailure_Propagates()
    {
        var client = Client(FakeProvider.Failing("fake", new ProviderUnavailableException("fake", "down")));

        var ex = await Assert.ThrowsAsync<ProviderUnavailableException>(() => client.SearchAndExtractAsync("query", cancellationToken: Ct));
        Assert.Equal("fake", ex.Provider);
    }

    [Fact]
    public async Task SearchAndExtractAsync_PassesOptionsToTheProvider()
    {
        var provider = new FakeProvider("fake", "https://a.example/");
        var options = new WebSearchOptions { Language = "en", Page = 2 };

        await Client(provider).SearchAndExtractAsync("query", options, cancellationToken: Ct);

        Assert.Same(options, provider.LastOptions);
    }

    [Fact]
    public async Task SearchAndExtractAsync_RespectsMaxConcurrency()
    {
        var urls = Enumerable.Range(1, 12).Select(i => $"https://site{i}.example/").ToArray();
        var fetcher = new FakeFetcher(delay: TimeSpan.FromMilliseconds(30));
        var client = Client(new FakeProvider("fake", urls), fetcher);

        await client.SearchAndExtractAsync("query", maxConcurrency: 3, cancellationToken: Ct);

        Assert.InRange(fetcher.MaxConcurrent, 1, 3);
    }

    [Fact]
    public async Task SearchAndExtractAsync_ValidatesArguments()
    {
        var client = Client(new FakeProvider("fake"));

        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.SearchAndExtractAsync(" ", cancellationToken: Ct));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.SearchAndExtractAsync("q", maxConcurrency: 0, cancellationToken: Ct));
    }

    [Fact]
    public async Task SearchAndExtractStreamingAsync_YieldsEveryHit()
    {
        var client = Client(new FakeProvider("fake", "https://a.example/", "https://b.example/", "https://c.example/"));

        var results = new List<PageResult>();
        await foreach (var result in client.SearchAndExtractStreamingAsync("query", cancellationToken: Ct))
            results.Add(result);

        Assert.Equal(3, results.Count);
        Assert.Equal([1, 2, 3], results.Select(r => r.Hit.Rank!.Value).Order());
    }

    [Fact]
    public async Task ExtractAsync_SingleHit()
    {
        var result = await Client(new FakeProvider("fake")).ExtractAsync(Hits.Make("https://a.example/"), Ct);

        var page = Assert.IsType<ExtractedPage>(result.Value);
        Assert.Equal("Extracted https://a.example/", page.Content.Title);
    }

    [Fact]
    public void PageResult_Default_IsEmpty()
    {
        PageResult empty = default;

        Assert.False(empty.Succeeded);
        Assert.Throws<InvalidOperationException>(() => empty.Hit);
    }

    [Fact]
    public void AddWebSearchClient_ResolvesWithRegisteredCollaborators()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IWebSearchProvider>(new FakeProvider("fake"));
        services.AddSingleton<IPageFetcher>(new FakeFetcher());
        services.AddSingleton<IContentExtractor>(new FakeExtractor());
        services.AddWebSearchClient();

        using var sp = services.BuildServiceProvider();

        Assert.Equal("fake", sp.GetRequiredService<WebSearchClient>().Provider.Name);
    }
}
