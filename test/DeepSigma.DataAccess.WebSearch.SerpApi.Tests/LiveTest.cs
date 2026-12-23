using DeepSigma.DataAccess.WebSearch.Abstraction;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DeepSigma.DataAccess.WebSearch.SerpApi.Tests;

/// <summary>
/// Runs against the real SerpApi when <c>SERPAPI_API_KEY</c> is set; skips otherwise. Costs at most one search credit
/// per run (none when SerpApi serves the identical search from its one-hour cache).
/// </summary>
public class LiveTest
{
    [Fact]
    [Trait("Category", "Live")]
    public async Task LiveTest_SerpApiKeyRequired()
    {
        var key = Environment.GetEnvironmentVariable("SERPAPI_API_KEY");
        if (string.IsNullOrWhiteSpace(key))
            Assert.Skip("SERPAPI_API_KEY is not set. Set it to run the live SerpApi test (costs one search credit).");

        var services = new ServiceCollection().AddSerpApi(o => o.ApiKey = key);
        await using var provider = services.BuildServiceProvider();
        var ct = TestContext.Current.CancellationToken;

        var account = await provider.GetRequiredService<SerpApiAPI>().Account.GetAccount(ct);
        Assert.NotNull(account);
        if (account.TotalSearchesLeft is <= 0)
            Assert.Skip("The SerpApi account has no searches left.");

        var hits = await provider.GetRequiredService<IWebSearchProvider>()
            .SearchAsync("open source", new WebSearchOptions { Language = "en", Country = "us" }, ct);

        Assert.NotEmpty(hits);
        Assert.All(hits, h =>
        {
            Assert.Equal("serpapi", h.Provider);
            Assert.Equal("google", h.Engine);
            Assert.NotNull(h.Rank);
        });
    }
}
