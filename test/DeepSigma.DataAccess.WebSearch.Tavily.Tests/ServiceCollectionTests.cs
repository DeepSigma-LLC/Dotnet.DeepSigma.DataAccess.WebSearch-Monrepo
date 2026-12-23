using DeepSigma.DataAccess.WebSearch.Abstraction;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace DeepSigma.DataAccess.WebSearch.Tavily.Tests;

public class ServiceCollectionTests
{
    [Fact]
    public void AddTavily_RegistersClientAndKeyedAndDefaultProvider()
    {
        var services = new ServiceCollection().AddTavily(o => o.ApiKey = "tvly-key");
        using var provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetRequiredService<TavilyAPI>());
        Assert.IsType<TavilySearchProvider>(provider.GetRequiredKeyedService<IWebSearchProvider>("tavily"));
        Assert.Equal("tavily", provider.GetRequiredService<IWebSearchProvider>().Name);
    }

    [Fact]
    public void AddTavily_DoesNotReplaceAnExistingDefault()
    {
        var services = new ServiceCollection();
        services.AddTransient<IWebSearchProvider, OtherProvider>();
        services.AddTavily(o => o.ApiKey = "tvly-key");
        using var provider = services.BuildServiceProvider();

        Assert.IsType<OtherProvider>(provider.GetRequiredService<IWebSearchProvider>());
        Assert.IsType<TavilySearchProvider>(provider.GetRequiredKeyedService<IWebSearchProvider>("tavily"));
    }

    [Fact]
    public void AddTavily_WithoutKey_FailsValidation()
    {
        var services = new ServiceCollection().AddTavily(_ => { });
        using var provider = services.BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<TavilyOptions>>().Value);
    }

    [Fact]
    public void AddTavily_FromOptionsInstance_CopiesSettings()
    {
        var services = new ServiceCollection().AddTavily(new TavilyOptions { ApiKey = "tvly-key", Timeout = TimeSpan.FromSeconds(7), ProjectId = "p1" });
        using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<TavilyOptions>>().Value;
        Assert.Equal("tvly-key", options.ApiKey);
        Assert.Equal(TimeSpan.FromSeconds(7), options.Timeout);
        Assert.Equal("p1", options.ProjectId);
    }

    private sealed class OtherProvider : IWebSearchProvider
    {
        public string Name => "other";

        public Task<IReadOnlyList<SearchHit>> SearchAsync(string query, WebSearchOptions? options = null, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SearchHit>>([]);
    }
}
