using DeepSigma.DataAccess.WebSearch.Abstraction;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace DeepSigma.DataAccess.WebSearch.SerpApi.Tests;

public class ServiceCollectionTests
{
    [Fact]
    public void AddSerpApi_RegistersClientAndKeyedAndDefaultProvider()
    {
        var services = new ServiceCollection().AddSerpApi(o => o.ApiKey = "key");
        using var provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetRequiredService<SerpApiAPI>());
        var keyed = provider.GetRequiredKeyedService<IWebSearchProvider>("serpapi");
        Assert.IsType<SerpApiSearchProvider>(keyed);
        Assert.Equal("serpapi", provider.GetRequiredService<IWebSearchProvider>().Name);
    }

    [Fact]
    public void AddSerpApi_DoesNotReplaceAnExistingDefault()
    {
        var services = new ServiceCollection();
        services.AddTransient<IWebSearchProvider, OtherProvider>();
        services.AddSerpApi(o => o.ApiKey = "key");
        using var provider = services.BuildServiceProvider();

        Assert.IsType<OtherProvider>(provider.GetRequiredService<IWebSearchProvider>());
        Assert.IsType<SerpApiSearchProvider>(provider.GetRequiredKeyedService<IWebSearchProvider>("serpapi"));
    }

    [Fact]
    public void AddSerpApi_WithoutKey_FailsValidation()
    {
        var services = new ServiceCollection().AddSerpApi(_ => { });
        using var provider = services.BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<SerpApiOptions>>().Value);
    }

    [Fact]
    public void AddSerpApi_FromOptionsInstance_CopiesSettings()
    {
        var services = new ServiceCollection().AddSerpApi(new SerpApiOptions { ApiKey = "key", Timeout = TimeSpan.FromSeconds(7) });
        using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<SerpApiOptions>>().Value;
        Assert.Equal("key", options.ApiKey);
        Assert.Equal(TimeSpan.FromSeconds(7), options.Timeout);
    }

    private sealed class OtherProvider : IWebSearchProvider
    {
        public string Name => "other";

        public Task<IReadOnlyList<SearchHit>> SearchAsync(string query, WebSearchOptions? options = null, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SearchHit>>([]);
    }
}
