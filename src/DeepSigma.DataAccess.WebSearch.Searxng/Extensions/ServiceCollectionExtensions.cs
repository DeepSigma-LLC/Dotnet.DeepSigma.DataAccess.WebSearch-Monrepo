using DeepSigma.DataAccess.WebSearch.Abstraction;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DeepSigma.DataAccess.WebSearch.Searxng;

/// <summary>Registers the SearXNG client and provider with dependency injection.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="SearxngClient"/> (as a typed <see cref="HttpClient"/> that retries HTTP 429/503,
    /// honoring <c>Retry-After</c>) and <see cref="SearxngSearchProvider"/> as an <see cref="IWebSearchProvider"/>.
    /// </summary>
    /// <remarks>
    /// The provider is registered under the service key <c>"searxng"</c>, and also as the default
    /// <see cref="IWebSearchProvider"/> when no other default has been registered yet. Options are validated at
    /// startup (<c>ValidateOnStart</c>) in hosted apps, otherwise on first use.
    /// </remarks>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Configures the instance settings. <see cref="SearxngOptions.BaseUri"/> is required.</param>
    /// <returns>The service collection, for chaining.</returns>
    public static IServiceCollection AddSearxng(this IServiceCollection services, Action<SearxngOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        services.AddOptions<SearxngOptions>()
            .Configure(configure)
            .Validate(o => o.BaseUri is not null, "SearxngOptions.BaseUri must be set, e.g. http://localhost:8080.")
            .ValidateOnStart();

        services.AddHttpClient(nameof(SearxngClient))
            .AddTypedClient((http, sp) => new SearxngClient(
                http,
                sp.GetRequiredService<IOptions<SearxngOptions>>().Value,
                sp.GetService<ILogger<SearxngClient>>()))
            .AddRetryAfterPolicy(o => o.MaxAttempts = 3);

        services.AddKeyedTransient<IWebSearchProvider>(SearxngClient.ProviderName,
            (sp, _) => new SearxngSearchProvider(sp.GetRequiredService<SearxngClient>()));
        services.TryAddTransient<IWebSearchProvider>(
            sp => sp.GetRequiredKeyedService<IWebSearchProvider>(SearxngClient.ProviderName));

        return services;
    }

    /// <summary>Registers SearXNG using an already-built <see cref="SearxngOptions"/>.</summary>
    /// <param name="services">The service collection.</param>
    /// <param name="options">The instance settings. <see cref="SearxngOptions.BaseUri"/> is required.</param>
    /// <returns>The service collection, for chaining.</returns>
    public static IServiceCollection AddSearxng(this IServiceCollection services, SearxngOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return services.AddSearxng(options.CopyTo);
    }
}
