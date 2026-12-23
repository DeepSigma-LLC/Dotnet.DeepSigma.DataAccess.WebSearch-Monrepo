namespace DeepSigma.DataAccess.WebSearch.Abstraction;

/// <summary>
/// Base type for every failure an <see cref="IWebSearchProvider"/> reports, whichever provider it is.
/// </summary>
/// <remarks>
/// <para>
/// This is a <c>closed</c> hierarchy: the set of failure kinds is fixed by this package, so a <c>switch</c>
/// expression over a <see cref="WebSearchException"/> that handles every subtype is exhaustive without a
/// default arm. If a future version adds a kind, those switches produce a compiler warning instead of
/// silently mishandling it.
/// </para>
/// <para>
/// Providers keep their native error detail as <see cref="Exception.InnerException"/>.
/// </para>
/// </remarks>
/// <param name="provider">The <see cref="IWebSearchProvider.Name"/> of the provider that failed.</param>
/// <param name="message">A message describing the failure.</param>
/// <param name="innerException">The provider-specific exception that caused the failure, if any.</param>
public closed class WebSearchException(string provider, string message, Exception? innerException = null)
    : Exception(message, innerException)
{
    /// <summary>The name of the provider that failed.</summary>
    public string Provider { get; } = provider;
}

/// <summary>
/// The provider could not be reached or did not answer in time (network failure, timeout, HTTP 5xx).
/// Usually transient: retrying later, or falling back to another provider, may succeed.
/// </summary>
public sealed class ProviderUnavailableException(string provider, string message, Exception? innerException = null)
    : WebSearchException(provider, message, innerException);

/// <summary>
/// The provider rejected the credentials (missing or invalid API key; HTTP 401/403).
/// </summary>
public sealed class AuthenticationFailedException(string provider, string message, Exception? innerException = null)
    : WebSearchException(provider, message, innerException);

/// <summary>
/// The provider is throttling requests (HTTP 429). Wait <see cref="RetryAfter"/>, when given, before retrying.
/// </summary>
public sealed class RateLimitedException(string provider, string message, TimeSpan? retryAfter = null, Exception? innerException = null)
    : WebSearchException(provider, message, innerException)
{
    /// <summary>How long the provider asked callers to wait, when it said.</summary>
    public TimeSpan? RetryAfter { get; } = retryAfter;
}

/// <summary>
/// The account's plan or quota is used up (e.g. HTTP 402, or a monthly search limit). Retrying won't help
/// until the quota resets or the plan changes.
/// </summary>
public sealed class QuotaExceededException(string provider, string message, Exception? innerException = null)
    : WebSearchException(provider, message, innerException);

/// <summary>
/// The provider rejected the request itself (HTTP 400/422: bad query or parameter combination).
/// The same request would fail on retry, and usually on other providers too.
/// </summary>
public sealed class InvalidSearchRequestException(string provider, string message, Exception? innerException = null)
    : WebSearchException(provider, message, innerException);

/// <summary>
/// The provider is reachable but set up in a way that prevents the request, e.g. a SearXNG instance with
/// JSON output disabled, or a wrong endpoint path. Fix the provider's configuration.
/// </summary>
public sealed class ProviderConfigurationException(string provider, string message, Exception? innerException = null)
    : WebSearchException(provider, message, innerException);

/// <summary>
/// The provider answered, but the response could not be understood (malformed or unexpected content).
/// </summary>
public sealed class ProviderResponseException(string provider, string message, Exception? innerException = null)
    : WebSearchException(provider, message, innerException);
