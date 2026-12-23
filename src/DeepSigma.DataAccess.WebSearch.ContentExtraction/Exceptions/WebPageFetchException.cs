namespace DeepSigma.DataAccess.WebSearch.ContentExtraction.Exceptions;

/// <summary>Base class for exceptions thrown by web page fetching operations.</summary>
public class WebPageFetchException : Exception
{
    /// <summary>The URL that was being fetched when the exception occurred.</summary>
    public string? Url { get; }

    /// <inheritdoc cref="Exception(string)"/>
    public WebPageFetchException(string message, string? url = null)
        : base(message)
    {
        Url = url;
    }

    /// <inheritdoc cref="Exception(string, Exception)"/>
    public WebPageFetchException(string message, string? url, Exception innerException)
        : base(message, innerException)
    {
        Url = url;
    }
}

/// <summary>
/// Thrown when the response Content-Type is not <c>text/html</c> and
/// <see cref="Fetchers.WebPageFetcherOptions.AllowNonHtmlContent"/> is <c>false</c>.
/// </summary>
public sealed class ContentTypeNotAllowedException : WebPageFetchException
{
    /// <summary>The actual Content-Type that was returned.</summary>
    public string? ContentType { get; }

    /// <inheritdoc cref="WebPageFetchException(string, string)"/>
    public ContentTypeNotAllowedException(string contentType, string? url = null)
        : base($"Unexpected content type '{contentType}'. Set AllowNonHtmlContent = true to allow non-HTML responses.", url)
    {
        ContentType = contentType;
    }
}

/// <summary>
/// Thrown when the response body exceeds <see cref="Fetchers.WebPageFetcherOptions.MaxResponseSizeBytes"/>.
/// </summary>
public sealed class ResponseTooLargeException : WebPageFetchException
{
    /// <summary>The actual response size in bytes (or character count) that exceeded the limit.</summary>
    public long ActualSize { get; }

    /// <summary>The configured size limit in bytes.</summary>
    public long Limit { get; }

    /// <inheritdoc cref="WebPageFetchException(string, string)"/>
    public ResponseTooLargeException(long actualSize, long limit, string? url = null)
        : base($"Response size {actualSize} exceeds the configured limit of {limit} bytes.", url)
    {
        ActualSize = actualSize;
        Limit = limit;
    }
}

/// <summary>
/// Thrown when the server answers with a non-success HTTP status code.
/// <para>
/// Permanent failures (for example 404 Not Found or 403 Forbidden) are thrown on the first attempt.
/// Transient failures (408, 429, 500, 502, 503, 504) are retried first and thrown only once
/// <see cref="Fetchers.WebPageFetcherOptions.MaxAttempts"/> is exhausted.
/// </para>
/// </summary>
public sealed class WebPageFetchHttpException : WebPageFetchException
{
    /// <summary>The HTTP status code returned by the server on the final attempt.</summary>
    public System.Net.HttpStatusCode StatusCode { get; }

    /// <summary>The number of attempts made before giving up.</summary>
    public int Attempts { get; }

    /// <summary>Initialises a new instance for the given status code, attempt count and URL.</summary>
    public WebPageFetchHttpException(System.Net.HttpStatusCode statusCode, int attempts, string? url = null)
        : base(BuildMessage(statusCode, attempts, url), url)
    {
        StatusCode = statusCode;
        Attempts = attempts;
    }

    private static string BuildMessage(System.Net.HttpStatusCode statusCode, int attempts, string? url)
    {
        var message = $"The request to '{url}' failed with HTTP {(int)statusCode} ({statusCode})";
        return attempts > 1 ? $"{message} after {attempts} attempt(s)." : $"{message}.";
    }
}

/// <summary>
/// Thrown when no HTTP response could be obtained (DNS failure, connection refused, TLS error, etc.)
/// after all retry attempts are exhausted. The underlying <see cref="HttpRequestException"/> is
/// available as <see cref="Exception.InnerException"/>.
/// </summary>
public sealed class WebPageFetchNetworkException : WebPageFetchException
{
    /// <summary>The number of attempts made before giving up.</summary>
    public int Attempts { get; }

    /// <summary>Initialises a new instance wrapping the final network error.</summary>
    public WebPageFetchNetworkException(int attempts, string? url, Exception innerException)
        : base($"The request to '{url}' failed after {attempts} attempt(s): {innerException.Message}", url, innerException)
    {
        Attempts = attempts;
    }
}

/// <summary>
/// Thrown when a fetch operation times out after all retry attempts are exhausted.
/// This distinguishes HTTP-timeout scenarios from user-initiated cancellations.
/// </summary>
public sealed class WebPageFetchTimeoutException : WebPageFetchException
{
    /// <summary>The number of attempts made before giving up.</summary>
    public int Attempts { get; }

    /// <inheritdoc cref="WebPageFetchException(string, string, Exception)"/>
    public WebPageFetchTimeoutException(int attempts, string? url, Exception innerException)
        : base($"The request to '{url}' timed out after {attempts} attempt(s).", url, innerException)
    {
        Attempts = attempts;
    }
}
