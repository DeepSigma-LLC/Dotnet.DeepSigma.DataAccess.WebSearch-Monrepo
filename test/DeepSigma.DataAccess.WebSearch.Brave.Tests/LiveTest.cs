using DeepSigma.DataAccess.WebSearch.Abstraction;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DeepSigma.DataAccess.WebSearch.Brave.Tests;

/// <summary>
/// Calls the real Brave Search API (one billed request). Skips when <c>BRAVE_API_KEY</c> is not set.
/// Run only these with <c>dotnet test --project ... --filter-trait "Category=Live"</c>.
/// </summary>
public class LiveTest
{
    [Fact]
    [Trait("Category", "Live")]
    public async Task LiveTest_BraveApiKeyRequired()
    {
        var key = Environment.GetEnvironmentVariable("BRAVE_API_KEY");
        if (string.IsNullOrWhiteSpace(key))
            Assert.Skip("BRAVE_API_KEY is not set. Set it to run the live Brave Search test.");

        var services = new ServiceCollection();
        services.AddBraveSearch(o =>
        {
            o.ApiKey = key;
            o.RequestsPerSecond = 1;
            o.UserAgent = "DeepSigma.WebSearch.LiveTest/1.0";
        });
        await using var provider = services.BuildServiceProvider();

        var brave = provider.GetRequiredKeyedService<IWebSearchProvider>("brave");
        var hits = await brave.SearchAsync("open source", new WebSearchOptions { ResultsPerPage = 5 }, TestContext.Current.CancellationToken);

        Assert.NotEmpty(hits);
        Assert.All(hits, h =>
        {
            Assert.Equal("brave", h.Provider);
            Assert.NotNull(h.Rank);
            Assert.True(Uri.IsWellFormedUriString(h.Url, UriKind.Absolute));
        });
    }
}
