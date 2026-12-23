using DeepSigma.DataAccess.WebSearch.Abstraction;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace DeepSigma.DataAccess.WebSearch.Brave.Tests;

public class DependencyInjectionTests
{
    [Fact]
    public async Task AddBraveSearch_RegistersClientAndKeyedDefaultProvider()
    {
        var services = new ServiceCollection();
        services.AddBraveSearch(o => o.ApiKey = "abc");
        await using var provider = services.BuildServiceProvider();

        var client = provider.GetRequiredService<BraveSearchAPI>();
        var keyed = provider.GetRequiredKeyedService<IWebSearchProvider>("brave");
        var fallback = provider.GetRequiredService<IWebSearchProvider>();

        Assert.Equal("abc", client.Options.ApiKey);
        Assert.IsType<BraveSearchProvider>(keyed);
        Assert.Equal("brave", fallback.Name);
    }

    [Fact]
    public async Task AddBraveSearch_DoesNotReplaceAnExistingDefault()
    {
        var services = new ServiceCollection();
        services.AddTransient<IWebSearchProvider, OtherProvider>();
        services.AddBraveSearch(o => o.ApiKey = "abc");
        await using var provider = services.BuildServiceProvider();

        Assert.IsType<OtherProvider>(provider.GetRequiredService<IWebSearchProvider>());
        Assert.IsType<BraveSearchProvider>(provider.GetRequiredKeyedService<IWebSearchProvider>("brave"));
    }

    [Fact]
    public async Task MissingApiKey_FailsValidation()
    {
        var services = new ServiceCollection();
        services.AddBraveSearch(o => o.ApiKey = Environment.GetEnvironmentVariable("BRAVE_TEST_KEY_THAT_IS_NEVER_SET"));
        await using var provider = services.BuildServiceProvider();

        var ex = Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<BraveOptions>>().Value);
        Assert.Contains("ApiKey", ex.Message);
    }

    [Fact]
    public async Task AddBraveSearch_WithOptionsObject_CopiesSettings()
    {
        var services = new ServiceCollection();
        services.AddBraveSearch(new BraveOptions { ApiKey = "xyz", RequestsPerSecond = 1, Timeout = TimeSpan.FromSeconds(5) });
        await using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<BraveSearchAPI>().Options;
        Assert.Equal("xyz", options.ApiKey);
        Assert.Equal(1, options.RequestsPerSecond);
        Assert.Equal(TimeSpan.FromSeconds(5), options.Timeout);
    }

    private sealed class OtherProvider : IWebSearchProvider
    {
        public string Name => "other";

        public Task<IReadOnlyList<SearchHit>> SearchAsync(string query, WebSearchOptions? options = null, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SearchHit>>([]);
    }
}
