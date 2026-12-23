using DeepSigma.DataAccess.WebSearch.Abstraction;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DeepSigma.DataAccess.WebSearch.SerpApi;

/// <summary>Registers the SerpApi client and provider with dependency injection.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="SerpApiAPI"/> (as a typed <see cref="HttpClient"/> that retries HTTP 429/503, honoring
    /// <c>Retry-After</c>) and <see cref="SerpApiSearchProvider"/> as an <see cref="IWebSearchProvider"/>.
    /// </summary>
    /// <remarks>
    /// The provider is registered under the service key <c>"serpapi"</c>, and also as the default
    /// <see cref="IWebSearchProvider"/> when no other default has been registered yet. Options are validated at
    /// startup (<c>ValidateOnStart</c>) in hosted apps, otherwise on first use.
    /// </remarks>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Configures the settings. <see cref="SerpApiOptions.ApiKey"/> is required.</param>
    /// <returns>The service collection, for chaining.</returns>
    public static IServiceCollection AddSerpApi(this IServiceCollection services, Action<SerpApiOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        services.AddOptions<SerpApiOptions>()
            .Configure(configure)
            .Validate(o => !string.IsNullOrWhiteSpace(o.ApiKey),
                "SerpApiOptions.ApiKey must be set (e.g. from the SERPAPI_API_KEY environment variable).")
            .ValidateOnStart();

        services.AddHttpClient(nameof(SerpApiAPI))
            .AddTypedClient((http, sp) => new SerpApiAPI(
                http,
                sp.GetRequiredService<IOptions<SerpApiOptions>>().Value,
                sp.GetService<ILogger<SerpApiAPI>>()))
            .AddRetryAfterPolicy(o => o.MaxAttempts = 3);

        services.AddKeyedTransient<IWebSearchProvider>(SerpApiAPI.ProviderName,
            (sp, _) => new SerpApiSearchProvider(sp.GetRequiredService<SerpApiAPI>()));
        services.TryAddTransient<IWebSearchProvider>(
            sp => sp.GetRequiredKeyedService<IWebSearchProvider>(SerpApiAPI.ProviderName));

        return services;
    }

    /// <summary>Registers SerpApi using an already-built <see cref="SerpApiOptions"/>.</summary>
    /// <param name="services">The service collection.</param>
    /// <param name="options">The settings. <see cref="SerpApiOptions.ApiKey"/> is required.</param>
    /// <returns>The service collection, for chaining.</returns>
    public static IServiceCollection AddSerpApi(this IServiceCollection services, SerpApiOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return services.AddSerpApi(options.CopyTo);
    }
}
