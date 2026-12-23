using DeepSigma.DataAccess.WebSearch.Abstraction;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace DeepSigma.DataAccess.WebSearch.Client;

/// <summary>Registers <see cref="WebSearchClient"/> and provider combinations with dependency injection.</summary>
/// <remarks>
/// Provider packages register themselves under a service key equal to their name (e.g. <c>AddSearxng()</c>
/// registers the key <c>"searxng"</c>) and as the default <see cref="IWebSearchProvider"/> if none is set yet.
/// The methods here pick which provider, or which combination, is the default.
/// </remarks>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="WebSearchClient"/>. It uses the default <see cref="IWebSearchProvider"/>,
    /// <see cref="IPageFetcher"/> and <see cref="IContentExtractor"/>, which must be registered too
    /// (e.g. with <c>AddSearxng()</c> and <c>AddWebPageDataExtraction()</c>).
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection, for chaining.</returns>
    public static IServiceCollection AddWebSearchClient(this IServiceCollection services)
    {
        services.TryAddTransient<WebSearchClient>();
        return services;
    }

    /// <summary>
    /// Makes the provider registered under <paramref name="providerKey"/> the default <see cref="IWebSearchProvider"/>,
    /// e.g. to choose a provider from configuration.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="providerKey">A provider name, e.g. <c>searxng</c>. That provider must be registered.</param>
    /// <returns>The service collection, for chaining.</returns>
    public static IServiceCollection UseWebSearchProvider(this IServiceCollection services, string providerKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(providerKey);
        services.Replace(ServiceDescriptor.Transient<IWebSearchProvider>(
            sp => sp.GetRequiredKeyedService<IWebSearchProvider>(providerKey)));
        return services;
    }

    /// <summary>
    /// Registers a <see cref="FallbackSearchProvider"/> over the named providers (tried in the order given) and makes
    /// it the default <see cref="IWebSearchProvider"/>. It is also registered under the key <c>"fallback"</c>.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="providerKeys">Provider names, e.g. <c>"brave", "searxng"</c>. Each must be registered.</param>
    /// <returns>The service collection, for chaining.</returns>
    public static IServiceCollection AddFallbackSearchProvider(this IServiceCollection services, params string[] providerKeys)
    {
        RequireKeys(providerKeys);
        services.AddKeyedTransient<IWebSearchProvider>(FallbackSearchProvider.ProviderName, (sp, _) =>
            new FallbackSearchProvider(Resolve(sp, providerKeys), sp.GetService<ILogger<FallbackSearchProvider>>()));
        return services.UseWebSearchProvider(FallbackSearchProvider.ProviderName);
    }

    /// <summary>
    /// Registers a <see cref="MergedSearchProvider"/> over the named providers and makes it the default
    /// <see cref="IWebSearchProvider"/>. It is also registered under the key <c>"merged"</c>.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="providerKeys">Provider names, e.g. <c>"brave", "searxng"</c>. Each must be registered.</param>
    /// <returns>The service collection, for chaining.</returns>
    public static IServiceCollection AddMergedSearchProvider(this IServiceCollection services, params string[] providerKeys)
    {
        RequireKeys(providerKeys);
        services.AddKeyedTransient<IWebSearchProvider>(MergedSearchProvider.ProviderName, (sp, _) =>
            new MergedSearchProvider(Resolve(sp, providerKeys), sp.GetService<ILogger<MergedSearchProvider>>()));
        return services.UseWebSearchProvider(MergedSearchProvider.ProviderName);
    }

    private static void RequireKeys(string[] providerKeys)
    {
        ArgumentNullException.ThrowIfNull(providerKeys);
        if (providerKeys.Length == 0 || providerKeys.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("Name at least one provider, e.g. \"searxng\".", nameof(providerKeys));
    }

    private static IEnumerable<IWebSearchProvider> Resolve(IServiceProvider sp, string[] keys) =>
        keys.Select(key => sp.GetRequiredKeyedService<IWebSearchProvider>(key));
}
