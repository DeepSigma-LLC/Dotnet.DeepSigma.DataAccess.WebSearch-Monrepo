using System.Net;
using System.Text.Json;
using DeepSigma.DataAccess.Web;
using DeepSigma.DataAccess.WebSearch.Abstraction;

namespace DeepSigma.DataAccess.WebSearch.Serper;

/// <summary>
/// Detects Serper's error shape, <c>{"message": "...", "statusCode": 403}</c>, and turns it into the shared
/// <see cref="WebSearchException"/> family.
/// </summary>
/// <remarks>
/// <para>
/// Serper reports failures with a 4xx/5xx status and a JSON body carrying <c>message</c> and <c>statusCode</c>
/// (malformed requests can also get a plain HTML "Bad Request" page). The guard also catches that shape inside an
/// HTTP 200, so it never parses to an empty result. The message decides the exception where it can, then the status:
/// </para>
/// <list type="table">
///   <listheader><term>Message (or status)</term><description>Exception</description></listheader>
///   <item><term>"Not enough credits", any message about credits, HTTP 402</term><description><see cref="QuotaExceededException"/></description></item>
///   <item><term>"Unauthorized." (invalid or missing key, HTTP 403), HTTP 401</term><description><see cref="AuthenticationFailedException"/></description></item>
///   <item><term>Rate limit / too many requests, HTTP 429</term><description><see cref="RateLimitedException"/> with <c>Retry-After</c></description></item>
///   <item><term>HTTP 5xx</term><description><see cref="ProviderUnavailableException"/></description></item>
///   <item><term>Other 4xx (bad parameters, malformed body)</term><description><see cref="InvalidSearchRequestException"/></description></item>
/// </list>
/// </remarks>
public static class SerperResponseGuard
{
    /// <summary>The guard as a <see cref="JsonResponseGuard"/>, for <see cref="HttpApi"/> and <see cref="Serializer.LoadFromJson{T}"/>.</summary>
    public static JsonResponseGuard Guard { get; } = Check;

    /// <summary>Throws when <paramref name="root"/> is a Serper error body.</summary>
    /// <param name="root">The JSON root of a Serper response.</param>
    /// <exception cref="WebSearchException">The response is a Serper error.</exception>
    public static void Check(JsonElement root)
    {
        if (ReadError(root) is { } error)
            throw ToException(error.Message, error.Status, retryAfter: null);
    }

    /// <summary>Throws when <paramref name="json"/> is a Serper error body. Text that is not JSON is ignored here (the parser reports it).</summary>
    /// <param name="json">A raw Serper response body.</param>
    /// <exception cref="WebSearchException">The response is a Serper error.</exception>
    public static void Check(string json)
    {
        if (TryReadError(json) is { } error)
            throw ToException(error.Message, error.Status, retryAfter: null);
    }

    /// <summary>Reads the error from a JSON body, or <see langword="null"/> when there is none or it is not JSON.</summary>
    internal static (string? Message, HttpStatusCode? Status)? TryReadError(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;
        try
        {
            using var document = JsonDocument.Parse(json);
            return ReadError(document.RootElement);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// An object is an error when it has a numeric <c>statusCode</c> of 400 or more, or a <c>message</c>/<c>error</c>
    /// string and none of the blocks a successful response carries (<c>searchParameters</c>).
    /// </summary>
    private static (string? Message, HttpStatusCode? Status)? ReadError(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
            return null;

        HttpStatusCode? status = root.TryGetProperty("statusCode", out var code) && code.ValueKind == JsonValueKind.Number
            && code.TryGetInt32(out var number) && number >= 400
                ? (HttpStatusCode)number
                : null;

        var message = Text(root, "message") ?? Text(root, "error");
        if (status is not null)
            return (message, status);
        if (message is not null && !root.TryGetProperty("searchParameters", out _))
            return (message, null);
        return null;
    }

    private static string? Text(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString())
            ? value.GetString()
            : null;

    /// <summary>Maps a Serper error message and/or HTTP status to the shared exception family.</summary>
    /// <param name="message">Serper's <c>message</c>, when the body had one.</param>
    /// <param name="status">The HTTP status (or the body's <c>statusCode</c>), or <see langword="null"/> when unknown.</param>
    /// <param name="retryAfter">The <c>Retry-After</c> delay, when given.</param>
    internal static WebSearchException ToException(string? message, HttpStatusCode? status, TimeSpan? retryAfter)
    {
        const string provider = SerperAPI.ProviderName;
        var code = (int?)status;
        var prefix = code is null ? "Serper reported an error" : $"Serper returned HTTP {code}";
        var text = string.IsNullOrWhiteSpace(message) ? $"{prefix}." : $"{prefix}: {message}";
        var m = message ?? "";

        if (Has(m, "credit"))
            return new QuotaExceededException(provider, text);
        if (Has(m, "unauthorized") || Has(m, "api key") || Has(m, "apikey") || Has(m, "forbidden"))
            return new AuthenticationFailedException(provider, text);
        if (Has(m, "rate limit") || Has(m, "too many requests"))
            return new RateLimitedException(provider, text, retryAfter);

        return code switch
        {
            401 or 403 => new AuthenticationFailedException(provider, text),
            402 => new QuotaExceededException(provider, text),
            429 => new RateLimitedException(provider, text, retryAfter),
            >= 500 => new ProviderUnavailableException(provider, text),
            _ => new InvalidSearchRequestException(provider, text),
        };
    }

    private static bool Has(string message, string fragment) =>
        message.Contains(fragment, StringComparison.OrdinalIgnoreCase);
}
