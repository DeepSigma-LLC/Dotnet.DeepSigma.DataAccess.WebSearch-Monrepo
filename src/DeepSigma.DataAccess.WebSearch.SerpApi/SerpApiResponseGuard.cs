using System.Net;
using System.Text.Json;
using DeepSigma.DataAccess.Web;
using DeepSigma.DataAccess.WebSearch.Abstraction;

namespace DeepSigma.DataAccess.WebSearch.SerpApi;

/// <summary>
/// Detects SerpApi's in-body error shape, <c>{"error": "..."}</c>, and turns it into the shared
/// <see cref="WebSearchException"/> family.
/// </summary>
/// <remarks>
/// <para>
/// SerpApi reports some failures inside an HTTP 200 body and others with a 4xx/5xx status plus the same
/// <c>error</c> field. The message decides the exception where it can:
/// </para>
/// <list type="table">
///   <listheader><term>Message (or status)</term><description>Exception</description></listheader>
///   <item><term>"Invalid API key…", missing key (HTTP 401/403)</term><description><see cref="AuthenticationFailedException"/></description></item>
///   <item><term>"Your account has run out of searches." (HTTP 429), plan/credit limits, HTTP 402</term><description><see cref="QuotaExceededException"/></description></item>
///   <item><term>Hourly throughput limit, other HTTP 429</term><description><see cref="RateLimitedException"/> with <c>Retry-After</c></description></item>
///   <item><term>"…try again later." (HTTP 500/503), other HTTP 5xx</term><description><see cref="ProviderUnavailableException"/></description></item>
///   <item><term>Missing or bad parameter (HTTP 400/404/410/422), other in-body errors</term><description><see cref="InvalidSearchRequestException"/></description></item>
/// </list>
/// <para>
/// "<i>Engine</i> hasn't returned any results for this query." is <b>not</b> an error: the search succeeded and found
/// nothing, so the guard lets it through and the response parses with empty results.
/// </para>
/// </remarks>
public static class SerpApiResponseGuard
{
    /// <summary>The guard as a <see cref="JsonResponseGuard"/>, for <see cref="HttpApi"/> and <see cref="Serializer.LoadFromJson{T}"/>.</summary>
    public static JsonResponseGuard Guard { get; } = Check;

    /// <summary>Throws when <paramref name="root"/> carries a SerpApi error other than "no results".</summary>
    /// <param name="root">The JSON root of a SerpApi response.</param>
    /// <exception cref="WebSearchException">The response is a SerpApi error.</exception>
    public static void Check(JsonElement root)
    {
        if (ReadError(root) is { } error && !IsNoResultsMessage(error))
            throw ToException(error, status: null, retryAfter: null);
    }

    /// <summary>
    /// Throws when <paramref name="json"/> carries a SerpApi error other than "no results". Text that is not JSON is
    /// ignored here (the parser reports it).
    /// </summary>
    /// <param name="json">A raw SerpApi response body.</param>
    /// <exception cref="WebSearchException">The response is a SerpApi error.</exception>
    public static void Check(string json)
    {
        if (TryReadError(json) is { } error && !IsNoResultsMessage(error))
            throw ToException(error, status: null, retryAfter: null);
    }

    /// <summary>
    /// <see langword="true"/> for SerpApi's "found nothing" message (e.g. "Google hasn't returned any results for this
    /// query."), which accompanies a successful, empty search.
    /// </summary>
    /// <param name="message">The <c>error</c> message.</param>
    public static bool IsNoResultsMessage(string message) =>
        message.Contains("returned any results", StringComparison.OrdinalIgnoreCase);

    /// <summary>Reads the <c>error</c> string from a JSON body, or <see langword="null"/> when there is none or it is not JSON.</summary>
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

    private static string? ReadError(JsonElement root) =>
        root.ValueKind == JsonValueKind.Object
        && root.TryGetProperty("error", out var error)
        && error.ValueKind == JsonValueKind.String
        && !string.IsNullOrWhiteSpace(error.GetString())
            ? error.GetString()
            : null;

    /// <summary>Maps a SerpApi error message and/or HTTP status to the shared exception family.</summary>
    /// <param name="message">SerpApi's <c>error</c> message, when the body had one.</param>
    /// <param name="status">The HTTP status, or <see langword="null"/> for an error inside an HTTP 200.</param>
    /// <param name="retryAfter">The <c>Retry-After</c> delay, when given.</param>
    internal static WebSearchException ToException(string? message, HttpStatusCode? status, TimeSpan? retryAfter)
    {
        const string provider = SerpApiAPI.ProviderName;
        var code = (int?)status;
        var prefix = code is null ? "SerpApi reported an error" : $"SerpApi returned HTTP {code}";
        var text = string.IsNullOrWhiteSpace(message) ? $"{prefix}." : $"{prefix}: {message}";
        var m = message ?? "";

        if (Has(m, "invalid api key") || Has(m, "api key") && (Has(m, "missing") || Has(m, "invalid")) || Has(m, "api_key"))
            return new AuthenticationFailedException(provider, text);
        if (Has(m, "run out of searches") || Has(m, "out of searches") || Has(m, "no searches left") || Has(m, "upgrade your plan"))
            return new QuotaExceededException(provider, text);
        if (Has(m, "hourly") || Has(m, "throughput") || Has(m, "rate limit") || Has(m, "too many requests"))
            return new RateLimitedException(provider, text, retryAfter);
        if (Has(m, "try again later"))
            return new ProviderUnavailableException(provider, text);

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
