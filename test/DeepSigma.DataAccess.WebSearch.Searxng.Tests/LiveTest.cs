using DeepSigma.DataAccess.WebSearch.Abstraction;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DeepSigma.DataAccess.WebSearch.Searxng.Tests;

/// <summary>
/// Runs against a real SearXNG instance (start one with <c>docker compose up -d</c> from the repo root).
/// Skips when none is reachable.
/// </summary>
public class LiveTest
{
    private static readonly Uri InstanceUri = new("http://localhost:8080");

    /// <summary>True when the host answers at all (any HTTP response), false on a network-level failure.</summary>
    private static async Task<bool> IsInstanceReachableAsync()
    {
        using var probe = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
        try
        {
            await probe.GetAsync(InstanceUri);
            return true;
        }
        catch
        {
            return false;
        }
    }

    [Fact]
    [Trait("Category", "Live")]
    public async Task LiveTest_SearxngRequired()
    {
        if (!await IsInstanceReachableAsync())
            Assert.Skip($"No SearXNG instance reachable at {InstanceUri}. Start one to run live tests.");

        var services = new ServiceCollection();
        services.AddSearxng(new SearxngOptions
        {
            BaseUri = InstanceUri,
            Timeout = TimeSpan.FromSeconds(10),
            UserAgent = "DeepSigma.WebSearch.LiveTest/1.0",
        });
        await using var provider = services.BuildServiceProvider();

        var searxng = provider.GetRequiredService<IWebSearchProvider>();

        try
        {
            var hits = await searxng.SearchAsync("open source", cancellationToken: TestContext.Current.CancellationToken);

            Assert.NotEmpty(hits);
            Assert.All(hits, h => Assert.Equal("searxng", h.Provider));
        }
        catch (ProviderConfigurationException ex)
        {
            Assert.Skip($"The SearXNG instance at {InstanceUri} is misconfigured: {ex.Message}");
        }
    }
}
