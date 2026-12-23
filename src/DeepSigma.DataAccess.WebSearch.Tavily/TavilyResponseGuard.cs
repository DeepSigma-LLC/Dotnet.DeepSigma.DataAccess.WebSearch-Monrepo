using System.Net;
using System.Text.Json;
using DeepSigma.DataAccess.Web;
using DeepSigma.DataAccess.WebSearch.Abstraction;

namespace DeepSigma.DataAccess.WebSearch.Tavily;

/// <summary>
/// Reads Tavily's error bodies and maps Tavily failures to the shared <see cref="WebSearchException"/> family.
/// </summary>
/// <remarks>
/// <para>
/// Tavily reports errors with an HTTP status and a body of <c>{"detail": {"error": "..."}}</c> (HTTP 422 validation
/// errors carry <c>{"detail": [{"loc": [...], "msg": "..."}]}</c> instead). The status decides the exception:
/// </para>
/// <list type="table">
///   <listheader><term>HTTP status</term><description>Exception</description></listheader>
///   <item><term>401 missing or invalid API key</term><description><see cref="AuthenticationFailedException"/></description></item>
///   <item><term>432 plan or key credit limit reached, 433 pay-as-you-go limit reached, 402</term><description><see cref="QuotaExceededException"/></description></item>
///   <item><term>429 too many requests</term><description><see cref="RateLimitedException"/> with <c>Retry-After</c></description></item>
///   <item><term>400, 403 (Crawl/Map: URL not supported), 422 and other 4xx</term><description><see cref="InvalidSearchRequestException"/></description></item>
///   <item><term>434 (live fetching temporarily at capacity), 5xx</term><description><see cref="ProviderUnavailableException"/></description></item>
/// </list>
/// <para>
/// Tavily does not document errors inside an HTTP 200, but the guard still throws when a 200 body has the error
/// shape, so it cannot parse to an empty result. The message then decides the exception.
/// </para>
/// </remarks>
public static class TavilyResponseGuard
{
    /// <summary>The guard as a <see cref="JsonResponseGuard"/>, for <see cref="HttpApi"/> and <see cref="Serializer.LoadFromJson{T}"/>.</summary>
    public static JsonResponseGuard Guard { get; } = Check;

    /// <summary>Throws when <paramref name="root"/> is a Tavily error body.</summary>
    /// <param name="root">The JSON root of a Tavily response.</param>
    /// <exception cref="WebSearchException">The response is a Tavily error.</exception>
    public static void Check(JsonElement root)
    {
        if (ReadError(root) is { } error)
            throw ToException(error, status: null, retryAfter: null);
    }

    /// <summary>Throws when <paramref name="json"/> is a Tavily error body. Text that is not JSON is ignored here (the parser reports it).</summary>
    /// <param name="json">A raw Tavily response body.</param>
    /// <exception cref="WebSearchException">The response is a Tavily error.</exception>
    public static void Check(string json)
    {
        if (TryReadError(json) is { } error)
            throw ToException(error, status: null, retryAfter: null);
    }

    /// <summary>Reads the error message from a JSON body, or <see langword="null"/> when there is none or it is not JSON.</summary>
    internal static string? TryReadError(string? json)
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

    private static string? ReadError(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
            return null;

        if (root.TryGetProperty("detail", out var detail))
        {
            return detail.ValueKind switch
            {
                JsonValueKind.Object => ReadDetailObject(detail),
                JsonValueKind.String => NonBlank(detail.GetString()),
                JsonValueKind.Array => ReadValidationErrors(detail),
                _ => null,
            };
        }

        return root.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.String
            ? NonBlank(error.GetString())
            : null;
    }

    private static string? ReadDetailObject(JsonElement detail)
    {
        var message = detail.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.String
            ? NonBlank(error.GetString())
            : null;
        message ??= detail.TryGetProperty("message", out var m) && m.ValueKind == JsonValueKind.String ? NonBlank(m.GetString()) : null;
        message ??= "Tavily returned an error.";

        // Extract's 400 lists the URLs that failed validation.
        if (detail.TryGetProperty("failed_results", out var failed) && failed.ValueKind == JsonValueKind.Array)
        {
            var reasons = failed.EnumerateArray()
                .Where(f => f.ValueKind == JsonValueKind.Object)
                .Take(3)
                .Select(f => $"{Str(f, "url")}: {Str(f, "error")}")
                .ToList();
            if (reasons.Count > 0)
                message += " (" + string.Join("; ", reasons) + ")";
        }
        return message;
    }

    private static string? ReadValidationErrors(JsonElement detail)
    {
        var messages = detail.EnumerateArray()
            .Where(e => e.ValueKind == JsonValueKind.Object)
            .Select(e =>
            {
                var location = e.TryGetProperty("loc", out var loc) && loc.ValueKind == JsonValueKind.Array
                    ? string.Join('.', loc.EnumerateArray().Select(l => l.ToString()))
                    : null;
                var msg = Str(e, "msg") ?? "invalid value";
                return string.IsNullOrEmpty(location) ? msg : $"{location}: {msg}";
            })
            .ToList();
        return messages.Count > 0 ? string.Join("; ", messages) : null;
    }

    private static string? Str(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static string? NonBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;

    /// <summary>Maps a Tavily error message and/or HTTP status to the shared exception family.</summary>
    /// <param name="message">Tavily's error message, when the body had one.</param>
    /// <param name="status">The HTTP status, or <see langword="null"/> for an error inside an HTTP 200.</param>
    /// <param name="retryAfter">The <c>Retry-After</c> delay, when given.</param>
    internal static WebSearchException ToException(string? message, HttpStatusCode? status, TimeSpan? retryAfter)
    {
        const string provider = TavilyAPI.ProviderName;
        var code = (int?)status;
        var prefix = code is null ? "Tavily reported an error" : $"Tavily returned HTTP {code}";
        var text = string.IsNullOrWhiteSpace(message) ? $"{prefix}." : $"{prefix}: {message}";

        return code switch
        {
            401 => new AuthenticationFailedException(provider, text),
            402 or 432 or 433 => new QuotaExceededException(provider, text),
            429 => new RateLimitedException(provider, text, retryAfter),
            434 or >= 500 => new ProviderUnavailableException(provider, text),
            >= 400 => new InvalidSearchRequestException(provider, text),
            _ => FromMessage(message ?? "", text, retryAfter),
        };
    }

    private static WebSearchException FromMessage(string m, string text, TimeSpan? retryAfter)
    {
        const string provider = TavilyAPI.ProviderName;
        if (Has(m, "unauthorized") || Has(m, "api key"))
            return new AuthenticationFailedException(provider, text);
        if (Has(m, "usage limit") || Has(m, "upgrade your plan") || Has(m, "credits"))
            return new QuotaExceededException(provider, text);
        if (Has(m, "excessive requests") || Has(m, "rate limit") || Has(m, "too many requests"))
            return new RateLimitedException(provider, text, retryAfter);
        if (Has(m, "internal server error") || Has(m, "temporarily unavailable"))
            return new ProviderUnavailableException(provider, text);
        return new InvalidSearchRequestException(provider, text);
    }

    private static bool Has(string message, string fragment) =>
        message.Contains(fragment, StringComparison.OrdinalIgnoreCase);
}
