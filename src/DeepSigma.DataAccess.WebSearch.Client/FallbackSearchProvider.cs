using System.Runtime.ExceptionServices;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace DeepSigma.DataAccess.WebSearch.Client;

/// <summary>
/// An <see cref="IWebSearchProvider"/> that tries several providers in order and returns the first useful answer,
/// e.g. Brave first, then SearXNG when Brave is rate-limited or down.
/// </summary>
/// <remarks>
/// <para>
/// The next provider is tried when the current one throws a <see cref="WebSearchException"/> that
/// <see cref="ShouldFallBack"/> says is worth falling back on, or (by default) when it returns no hits.
/// An <see cref="InvalidSearchRequestException"/> is not retried elsewhere: a bad query fails everywhere.
/// </para>
/// <para>
/// When every provider fails, the last provider's exception is rethrown. If some provider succeeded with no
/// hits, the empty list is returned instead. Hits keep the name of the provider that actually produced them.
/// </para>
/// </remarks>
public sealed class FallbackSearchProvider : IWebSearchProvider
{
    /// <summary>The name this provider reports and its DI service key: <c>fallback</c>.</summary>
    public const string ProviderName = "fallback";

    private readonly IReadOnlyList<IWebSearchProvider> _providers;
    private readonly ILogger _logger;

    /// <summary>Creates a fallback chain.</summary>
    /// <param name="providers">The providers to try, in order. At least one is required.</param>
    /// <param name="logger">Optional logger; each fallback is logged as a warning.</param>
    /// <exception cref="ArgumentException"><paramref name="providers"/> is empty.</exception>
    public FallbackSearchProvider(IEnumerable<IWebSearchProvider> providers, ILogger<FallbackSearchProvider>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(providers);
        _providers = [.. providers];
        if (_providers.Count == 0)
            throw new ArgumentException("A fallback chain needs at least one provider.", nameof(providers));
        _logger = logger ?? NullLogger<FallbackSearchProvider>.Instance;
    }

    /// <summary>Whether a provider that returns no hits counts as a failure worth falling back on. Defaults to <see langword="true"/>.</summary>
    public bool FallBackOnEmptyResults { get; init; } = true;

    /// <summary>The providers in the order they are tried.</summary>
    public IReadOnlyList<IWebSearchProvider> Providers => _providers;

    /// <inheritdoc/>
    public string Name => ProviderName;

    /// <inheritdoc/>
    public async Task<IReadOnlyList<SearchHit>> SearchAsync(string query, WebSearchOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);

        WebSearchException? lastError = null;
        IReadOnlyList<SearchHit>? emptyAnswer = null;

        foreach (var provider in _providers)
        {
            try
            {
                var hits = await provider.SearchAsync(query, options, cancellationToken).ConfigureAwait(false);
                if (hits.Count > 0 || !FallBackOnEmptyResults)
                    return hits;

                _logger.LogWarning("{Provider} returned no hits for {Query}; trying the next provider", provider.Name, query);
                emptyAnswer = hits;
            }
            catch (WebSearchException ex) when (ShouldFallBack(ex))
            {
                _logger.LogWarning(ex, "{Provider} failed ({Kind}); trying the next provider", provider.Name, ex.GetType().Name);
                lastError = ex;
            }
        }

        if (emptyAnswer is not null)
            return emptyAnswer;

        ExceptionDispatchInfo.Throw(lastError!);
        return [];  // unreachable
    }

    /// <summary>
    /// Whether <paramref name="error"/> is worth trying another provider for. Every failure kind is listed, so adding
    /// a kind to <see cref="WebSearchException"/> forces a decision here at compile time.
    /// </summary>
    /// <param name="error">The failure.</param>
    public static bool ShouldFallBack(WebSearchException error) => error switch
    {
        ProviderUnavailableException
            or RateLimitedException
            or QuotaExceededException
            or AuthenticationFailedException
            or ProviderConfigurationException
            or ProviderResponseException => true,
        InvalidSearchRequestException => false,
    };
}
