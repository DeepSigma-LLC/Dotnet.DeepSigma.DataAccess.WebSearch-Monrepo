using DeepSigma.DataAccess.WebSearch.Abstraction;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DeepSigma.DataAccess.WebSearch.Serper;

/// <summary>Registers the Serper client and provider with dependency injection.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="SerperAPI"/> (as a typed <see cref="HttpClient"/> that retries HTTP 429/503, honoring
    /// <c>Retry-After</c>) and <see cref="SerperSearchProvider"/> as an <see cref="IWebSearchProvider"/>.
    /// </summary>
    /// <remarks>
    /// The provider is registered under the service key <c>"serper"</c>, and also as the default
    /// <see cref="IWebSearchProvider"/> when no other default has been registered yet. Options are validated at
    /// startup (<c>ValidateOnStart</c>) in hosted apps, otherwise on first use.
    /// </remarks>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Configures the settings. <see cref="SerperOptions.ApiKey"/> is required.</param>
    /// <returns>The service collection, for chaining.</returns>
    public static IServiceCollection AddSerper(this IServiceCollection services, Action<SerperOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        services.AddOptions<SerperOptions>()
            .Configure(configure)
            .Validate(o => !string.IsNullOrWhiteSpace(o.ApiKey),
                "SerperOptions.ApiKey must be set (e.g. from the SERPER_API_KEY environment variable).")
            .ValidateOnStart();

        services.AddHttpClient(nameof(SerperAPI))
            .AddTypedClient((http, sp) => new SerperAPI(
                http,
                sp.GetRequiredService<IOptions<SerperOptions>>().Value,
                sp.GetService<ILogger<SerperAPI>>()))
            .AddRetryAfterPolicy(o => o.MaxAttempts = 3);

        services.AddKeyedTransient<IWebSearchProvider>(SerperAPI.ProviderName,
            (sp, _) => new SerperSearchProvider(sp.GetRequiredService<SerperAPI>()));
        services.TryAddTransient<IWebSearchProvider>(
            sp => sp.GetRequiredKeyedService<IWebSearchProvider>(SerperAPI.ProviderName));

        return services;
    }

    /// <summary>Registers Serper using an already-built <see cref="SerperOptions"/>.</summary>
    /// <param name="services">The service collection.</param>
    /// <param name="options">The settings. <see cref="SerperOptions.ApiKey"/> is required.</param>
    /// <returns>The service collection, for chaining.</returns>
    public static IServiceCollection AddSerper(this IServiceCollection services, SerperOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return services.AddSerper(options.CopyTo);
    }
}
