using DeepSigma.DataAccess.WebSearch.Abstraction;
using Microsoft.Extensions.DependencyInjection;

namespace DeepSigma.DataAccess.WebSearch.Client.Tests;

public class FallbackSearchProviderTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task UsesFirstProvider_WhenItSucceeds()
    {
        var first = new FakeProvider("first", "https://a.example/");
        var second = new FakeProvider("second", "https://b.example/");

        var hits = await new FallbackSearchProvider([first, second]).SearchAsync("q", cancellationToken: Ct);

        Assert.Equal("first", Assert.Single(hits).Provider);
        Assert.Equal(0, second.Calls);
    }

    public static TheoryData<WebSearchException> FallbackErrors => new()
    {
        new ProviderUnavailableException("first", "down"),
        new RateLimitedException("first", "slow down", TimeSpan.FromSeconds(1)),
        new QuotaExceededException("first", "out of searches"),
        new AuthenticationFailedException("first", "bad key"),
        new ProviderConfigurationException("first", "json disabled"),
        new ProviderResponseException("first", "garbage"),
    };

    [Theory]
    [MemberData(nameof(FallbackErrors))]
    public async Task FallsBack_OnRecoverableErrors(WebSearchException error)
    {
        var provider = new FallbackSearchProvider([FakeProvider.Failing("first", error), new FakeProvider("second", "https://b.example/")]);

        var hits = await provider.SearchAsync("q", cancellationToken: Ct);

        Assert.Equal("second", Assert.Single(hits).Provider);
    }

    [Fact]
    public async Task DoesNotFallBack_OnInvalidRequest()
    {
        var second = new FakeProvider("second", "https://b.example/");
        var provider = new FallbackSearchProvider([FakeProvider.Failing("first", new InvalidSearchRequestException("first", "bad query")), second]);

        await Assert.ThrowsAsync<InvalidSearchRequestException>(() => provider.SearchAsync("q", cancellationToken: Ct));
        Assert.Equal(0, second.Calls);
    }

    [Fact]
    public async Task FallsBack_OnEmptyResults_ByDefault()
    {
        var provider = new FallbackSearchProvider([new FakeProvider("first"), new FakeProvider("second", "https://b.example/")]);

        Assert.Equal("second", Assert.Single(await provider.SearchAsync("q", cancellationToken: Ct)).Provider);
    }

    [Fact]
    public async Task KeepsEmptyResults_WhenConfigured()
    {
        var second = new FakeProvider("second", "https://b.example/");
        var provider = new FallbackSearchProvider([new FakeProvider("first"), second]) { FallBackOnEmptyResults = false };

        Assert.Empty(await provider.SearchAsync("q", cancellationToken: Ct));
        Assert.Equal(0, second.Calls);
    }

    [Fact]
    public async Task RethrowsLastError_WhenEveryProviderFails()
    {
        var provider = new FallbackSearchProvider([
            FakeProvider.Failing("first", new ProviderUnavailableException("first", "down")),
            FakeProvider.Failing("second", new QuotaExceededException("second", "quota")),
        ]);

        var ex = await Assert.ThrowsAsync<QuotaExceededException>(() => provider.SearchAsync("q", cancellationToken: Ct));
        Assert.Equal("second", ex.Provider);
    }

    [Fact]
    public async Task ReturnsEmpty_WhenOneSucceededEmptyAndOthersFailed()
    {
        var provider = new FallbackSearchProvider([
            new FakeProvider("first"),
            FakeProvider.Failing("second", new ProviderUnavailableException("second", "down")),
        ]);

        Assert.Empty(await provider.SearchAsync("q", cancellationToken: Ct));
    }

    [Fact]
    public void RequiresAtLeastOneProvider()
    {
        Assert.Throws<ArgumentException>(() => new FallbackSearchProvider([]));
    }
}

public class MergedSearchProviderTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task InterleavesByRank_AndRenumbers()
    {
        var provider = new MergedSearchProvider([
            new FakeProvider("a", "https://a1.example/", "https://a2.example/", "https://a3.example/"),
            new FakeProvider("b", "https://b1.example/"),
        ]);

        var hits = await provider.SearchAsync("q", cancellationToken: Ct);

        Assert.Equal(["https://a1.example/", "https://b1.example/", "https://a2.example/", "https://a3.example/"], hits.Select(h => h.Url));
        Assert.Equal([1, 2, 3, 4], hits.Select(h => h.Rank!.Value));
        Assert.Equal(["a", "b", "a", "a"], hits.Select(h => h.Provider));
    }

    [Fact]
    public async Task RemovesDuplicateUrls_KeepingTheFirst()
    {
        var provider = new MergedSearchProvider([
            new FakeProvider("a", "https://www.Example.com/page/", "https://other.example/"),
            new FakeProvider("b", "http://example.com/page#section", "https://third.example/"),
        ]);

        var hits = await provider.SearchAsync("q", cancellationToken: Ct);

        Assert.Equal(["https://www.Example.com/page/", "https://other.example/", "https://third.example/"], hits.Select(h => h.Url));
        Assert.Equal("a", hits[0].Provider);
    }

    [Fact]
    public async Task SkipsFailedProviders_WhenAnotherSucceeds()
    {
        var provider = new MergedSearchProvider([
            FakeProvider.Failing("a", new RateLimitedException("a", "slow down")),
            new FakeProvider("b", "https://b1.example/"),
        ]);

        Assert.Equal("b", Assert.Single(await provider.SearchAsync("q", cancellationToken: Ct)).Provider);
    }

    [Fact]
    public async Task Throws_WhenEveryProviderFails()
    {
        var provider = new MergedSearchProvider([
            FakeProvider.Failing("a", new ProviderUnavailableException("a", "down")),
            FakeProvider.Failing("b", new QuotaExceededException("b", "quota")),
        ]);

        var ex = await Assert.ThrowsAsync<ProviderUnavailableException>(() => provider.SearchAsync("q", cancellationToken: Ct));
        Assert.Equal("a", ex.Provider);
    }

    [Theory]
    [InlineData("https://www.example.com/a/", "http://example.com/a")]
    [InlineData("https://example.com/a#top", "https://EXAMPLE.com/a")]
    public void DedupKey_TreatsCosmeticDifferencesAsEqual(string left, string right)
    {
        Assert.Equal(MergedSearchProvider.DedupKey(left), MergedSearchProvider.DedupKey(right), StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void DedupKey_KeepsQueryStrings()
    {
        Assert.NotEqual(MergedSearchProvider.DedupKey("https://example.com/?p=1"), MergedSearchProvider.DedupKey("https://example.com/?p=2"));
    }
}

public class ProviderRegistrationTests
{
    private static ServiceCollection WithProviders()
    {
        var services = new ServiceCollection();
        services.AddKeyedSingleton<IWebSearchProvider>("first", new FakeProvider("first", "https://a.example/"));
        services.AddKeyedSingleton<IWebSearchProvider>("second", new FakeProvider("second", "https://b.example/"));
        return services;
    }

    [Fact]
    public void UseWebSearchProvider_SelectsTheDefault()
    {
        var services = WithProviders();
        services.UseWebSearchProvider("second");

        using var sp = services.BuildServiceProvider();

        Assert.Equal("second", sp.GetRequiredService<IWebSearchProvider>().Name);
    }

    [Fact]
    public void AddFallbackSearchProvider_BecomesTheDefault_InOrder()
    {
        var services = WithProviders();
        services.AddFallbackSearchProvider("second", "first");

        using var sp = services.BuildServiceProvider();

        var fallback = Assert.IsType<FallbackSearchProvider>(sp.GetRequiredService<IWebSearchProvider>());
        Assert.Equal(["second", "first"], fallback.Providers.Select(p => p.Name));
        Assert.Same(fallback.GetType(), sp.GetRequiredKeyedService<IWebSearchProvider>("fallback").GetType());
    }

    [Fact]
    public void AddMergedSearchProvider_BecomesTheDefault()
    {
        var services = WithProviders();
        services.AddMergedSearchProvider("first", "second");

        using var sp = services.BuildServiceProvider();

        Assert.IsType<MergedSearchProvider>(sp.GetRequiredService<IWebSearchProvider>());
    }

    [Fact]
    public void CompositeRegistration_RequiresProviderNames()
    {
        Assert.Throws<ArgumentException>(() => new ServiceCollection().AddFallbackSearchProvider());
    }
}
