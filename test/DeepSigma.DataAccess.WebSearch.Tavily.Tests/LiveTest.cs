using DeepSigma.DataAccess.WebSearch.Abstraction;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DeepSigma.DataAccess.WebSearch.Tavily.Tests;

/// <summary>
/// Runs against the real Tavily API when <c>TAVILY_API_KEY</c> is set; skips otherwise. Costs one credit per run
/// (one basic search; the Usage call is free).
/// </summary>
public class LiveTest
{
    [Fact]
    [Trait("Category", "Live")]
    public async Task LiveTest_TavilyKeyRequired()
    {
        var key = Environment.GetEnvironmentVariable("TAVILY_API_KEY");
        if (string.IsNullOrWhiteSpace(key))
            Assert.Skip("TAVILY_API_KEY is not set. Set it to run the live Tavily test (costs one credit).");

        var services = new ServiceCollection().AddTavily(o => o.ApiKey = key);
        await using var provider = services.BuildServiceProvider();
        var ct = TestContext.Current.CancellationToken;

        var usage = await provider.GetRequiredService<TavilyAPI>().Usage.GetUsage(ct);
        Assert.NotNull(usage);
        if (usage.Account?.PlanCreditsLeft is <= 0 && usage.Account.PaygoLimit is null or <= 0)
            Assert.Skip("The Tavily account has no credits left.");

        var hits = await provider.GetRequiredService<IWebSearchProvider>()
            .SearchAsync("open source", new WebSearchOptions { ResultsPerPage = 5, Language = "en", Country = "us" }, ct);

        Assert.NotEmpty(hits);
        Assert.All(hits, h =>
        {
            Assert.Equal("tavily", h.Provider);
            Assert.NotNull(h.Rank);
            Assert.NotNull(h.Score);
        });
    }
}
