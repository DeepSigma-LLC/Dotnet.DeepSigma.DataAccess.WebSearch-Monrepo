using DeepSigma.DataAccess.WebSearch.Abstraction;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DeepSigma.DataAccess.WebSearch.Serper.Tests;

/// <summary>
/// Runs against the real Serper API when <c>SERPER_API_KEY</c> is set; skips otherwise. Costs two credits per run
/// (one search, one autocomplete).
/// </summary>
public class LiveTest
{
    [Fact]
    [Trait("Category", "Live")]
    public async Task LiveTest_SerperKeyRequired()
    {
        var key = Environment.GetEnvironmentVariable("SERPER_API_KEY");
        if (string.IsNullOrWhiteSpace(key))
            Assert.Skip("SERPER_API_KEY is not set. Set it to run the live Serper test (costs two credits).");

        var services = new ServiceCollection().AddSerper(o => o.ApiKey = key);
        await using var provider = services.BuildServiceProvider();
        var ct = TestContext.Current.CancellationToken;

        var hits = await provider.GetRequiredService<IWebSearchProvider>()
            .SearchAsync("open source", new WebSearchOptions { Language = "en", Country = "us" }, ct);

        Assert.NotEmpty(hits);
        Assert.All(hits, h =>
        {
            Assert.Equal("serper", h.Provider);
            Assert.Equal("google", h.Engine);
            Assert.NotNull(h.Rank);
        });

        var suggestions = await provider.GetRequiredService<SerperAPI>().Autocomplete.GetAutocomplete("open sou", cancellationToken: ct);
        Assert.NotEmpty(suggestions!.Suggestions);
    }
}
