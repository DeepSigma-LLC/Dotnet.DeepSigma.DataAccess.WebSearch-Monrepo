using DeepSigma.DataAccess.WebSearch.Abstraction;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace DeepSigma.DataAccess.WebSearch.Serper.Tests;

public class ServiceCollectionTests
{
    [Fact]
    public void AddSerper_RegistersClientAndKeyedAndDefaultProvider()
    {
        var services = new ServiceCollection().AddSerper(o => o.ApiKey = "key");
        using var provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetRequiredService<SerperAPI>());
        var keyed = provider.GetRequiredKeyedService<IWebSearchProvider>("serper");
        Assert.IsType<SerperSearchProvider>(keyed);
        Assert.Equal("serper", provider.GetRequiredService<IWebSearchProvider>().Name);
    }

    [Fact]
    public void AddSerper_DoesNotReplaceAnExistingDefault()
    {
        var services = new ServiceCollection();
        services.AddTransient<IWebSearchProvider, OtherProvider>();
        services.AddSerper(o => o.ApiKey = "key");
        using var provider = services.BuildServiceProvider();

        Assert.IsType<OtherProvider>(provider.GetRequiredService<IWebSearchProvider>());
        Assert.IsType<SerperSearchProvider>(provider.GetRequiredKeyedService<IWebSearchProvider>("serper"));
    }

    [Fact]
    public void AddSerper_WithoutKey_FailsValidation()
    {
        var services = new ServiceCollection().AddSerper(_ => { });
        using var provider = services.BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<SerperOptions>>().Value);
    }

    [Fact]
    public void AddSerper_FromOptionsInstance_CopiesSettings()
    {
        var services = new ServiceCollection().AddSerper(new SerperOptions { ApiKey = "key", Timeout = TimeSpan.FromSeconds(7) });
        using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<SerperOptions>>().Value;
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
