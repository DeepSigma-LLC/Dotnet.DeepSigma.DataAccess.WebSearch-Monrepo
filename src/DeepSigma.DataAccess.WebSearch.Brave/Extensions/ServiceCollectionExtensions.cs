using System.Net;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DeepSigma.DataAccess.WebSearch.Brave;

/// <summary>Registers the Brave Search client and provider with dependency injection.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="BraveSearchAPI"/> (as a typed <see cref="HttpClient"/> that spaces requests by
    /// <see cref="BraveOptions.RequestsPerSecond"/> and retries HTTP 429/503 with backoff) and
    /// <see cref="BraveSearchProvider"/> as an <see cref="IWebSearchProvider"/>.
    /// </summary>
    /// <remarks>
    /// The provider is registered under the service key <c>"brave"</c>, and also as the default
    /// <see cref="IWebSearchProvider"/> when no other default has been registered yet. Options are validated at
    /// startup (<c>ValidateOnStart</c>) in hosted apps, otherwise on first use. The request spacing is read from
    /// <paramref name="configure"/> at registration time.
    /// </remarks>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Configures the settings. <see cref="BraveOptions.ApiKey"/> is required.</param>
    /// <returns>The service collection, for chaining.</returns>
    public static IServiceCollection AddBraveSearch(this IServiceCollection services, Action<BraveOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        services.AddOptions<BraveOptions>()
            .Configure(configure)
            .Validate(o => !string.IsNullOrWhiteSpace(o.ApiKey),
                "BraveOptions.ApiKey must be set to your Brave Search API key (e.g. from the BRAVE_API_KEY environment variable).")
            .ValidateOnStart();

        // The throttle handler needs its interval now; read it from the same configure callback.
        var probe = new BraveOptions();
        configure(probe);

        services.AddHttpClient(nameof(BraveSearchAPI))
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                PooledConnectionLifetime = TimeSpan.FromMinutes(2),
                AutomaticDecompression = DecompressionMethods.All,
            })
            .AddTypedClient((http, sp) => new BraveSearchAPI(
                http,
                sp.GetRequiredService<IOptions<BraveOptions>>().Value,
                sp.GetService<ILogger<BraveSearchAPI>>()))
            .AddRetryAfterPolicy(o => o.MaxAttempts = 3)
            .AddMinIntervalThrottle(probe.MinInterval, BraveSearchAPI.ProviderName);

        services.AddKeyedTransient<IWebSearchProvider>(BraveSearchAPI.ProviderName,
            (sp, _) => new BraveSearchProvider(sp.GetRequiredService<BraveSearchAPI>()));
        services.TryAddTransient<IWebSearchProvider>(
            sp => sp.GetRequiredKeyedService<IWebSearchProvider>(BraveSearchAPI.ProviderName));

        return services;
    }

    /// <summary>Registers Brave Search using an already-built <see cref="BraveOptions"/>.</summary>
    /// <param name="services">The service collection.</param>
    /// <param name="options">The settings. <see cref="BraveOptions.ApiKey"/> is required.</param>
    /// <returns>The service collection, for chaining.</returns>
    public static IServiceCollection AddBraveSearch(this IServiceCollection services, BraveOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return services.AddBraveSearch(options.CopyTo);
    }
}
