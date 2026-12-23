using DeepSigma.DataAccess.WebSearch.Abstraction;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DeepSigma.DataAccess.WebSearch.Tavily;

/// <summary>Registers the Tavily client and provider with dependency injection.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="TavilyAPI"/> (as a typed <see cref="HttpClient"/> that retries HTTP 429/503, honoring
    /// <c>Retry-After</c>) and <see cref="TavilySearchProvider"/> as an <see cref="IWebSearchProvider"/>.
    /// </summary>
    /// <remarks>
    /// The provider is registered under the service key <c>"tavily"</c>, and also as the default
    /// <see cref="IWebSearchProvider"/> when no other default has been registered yet. Options are validated at
    /// startup (<c>ValidateOnStart</c>) in hosted apps, otherwise on first use.
    /// </remarks>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Configures the settings. <see cref="TavilyOptions.ApiKey"/> is required.</param>
    /// <returns>The service collection, for chaining.</returns>
    public static IServiceCollection AddTavily(this IServiceCollection services, Action<TavilyOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        services.AddOptions<TavilyOptions>()
            .Configure(configure)
            .Validate(o => !string.IsNullOrWhiteSpace(o.ApiKey),
                "TavilyOptions.ApiKey must be set (e.g. from the TAVILY_API_KEY environment variable).")
            .ValidateOnStart();

        services.AddHttpClient(nameof(TavilyAPI))
            .AddTypedClient((http, sp) => new TavilyAPI(
                http,
                sp.GetRequiredService<IOptions<TavilyOptions>>().Value,
                sp.GetService<ILogger<TavilyAPI>>()))
            .AddRetryAfterPolicy(o => o.MaxAttempts = 3);

        services.AddKeyedTransient<IWebSearchProvider>(TavilyAPI.ProviderName,
            (sp, _) => new TavilySearchProvider(sp.GetRequiredService<TavilyAPI>()));
        services.TryAddTransient<IWebSearchProvider>(
            sp => sp.GetRequiredKeyedService<IWebSearchProvider>(TavilyAPI.ProviderName));

        return services;
    }

    /// <summary>Registers Tavily using an already-built <see cref="TavilyOptions"/>.</summary>
    /// <param name="services">The service collection.</param>
    /// <param name="options">The settings. <see cref="TavilyOptions.ApiKey"/> is required.</param>
    /// <returns>The service collection, for chaining.</returns>
    public static IServiceCollection AddTavily(this IServiceCollection services, TavilyOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return services.AddTavily(options.CopyTo);
    }
}
