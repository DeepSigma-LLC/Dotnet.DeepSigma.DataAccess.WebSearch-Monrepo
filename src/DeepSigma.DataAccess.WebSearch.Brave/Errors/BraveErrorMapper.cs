using System.Globalization;
using System.Net;
using System.Text.Json;
using DeepSigma.DataAccess.Web;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Brave.Internal;

namespace DeepSigma.DataAccess.WebSearch.Brave;

/// <summary>
/// Turns a failed Brave response into the shared <see cref="WebSearchException"/> family. Brave's
/// <c>error.code</c> decides first (Brave answers an invalid key with HTTP 422, and both rate limiting and quota
/// exhaustion with HTTP 429), then the HTTP status.
/// </summary>
internal static class BraveErrorMapper
{
    private const string Provider = BraveSearchAPI.ProviderName;

    /// <summary>Maps a non-success <see cref="HttpApiResponse"/>.</summary>
    internal static WebSearchException Map(HttpApiResponse response)
    {
        var error = TryReadError(response.Body);
        var retryAfter = response.RetryAfter ?? RateLimitReset(response.Headers);
        return Map(error, (int)response.StatusCode, retryAfter, response.Body);
    }

    /// <summary>Maps a Brave error (from a body, or from an error inside an HTTP 200) and its status.</summary>
    internal static WebSearchException Map(BraveError? error, int status, TimeSpan? retryAfter, string? rawBody)
    {
        var detail = Describe(error, status, rawBody);

        return error?.Code switch
        {
            BraveErrorCodes.SubscriptionTokenInvalid => new AuthenticationFailedException(Provider,
                $"Brave rejected the API key. Check BraveOptions.ApiKey (the X-Subscription-Token). {detail}"),
            BraveErrorCodes.SubscriptionNotFound => new AuthenticationFailedException(Provider,
                $"Brave found no active plan for this API key. Subscribe to a plan in the Brave Search API dashboard. {detail}"),
            BraveErrorCodes.ResourceNotAllowed => new AuthenticationFailedException(Provider,
                $"This API key is not allowed to use this endpoint. {detail}"),
            BraveErrorCodes.OptionNotInPlan => new ProviderConfigurationException(Provider,
                $"Your Brave plan does not include this endpoint or option. {detail}"),
            BraveErrorCodes.ApiVersionNotFound => new ProviderConfigurationException(Provider,
                $"The endpoint has no such API version. Check BraveOptions.ApiVersion. {detail}"),
            BraveErrorCodes.RateLimited => new RateLimitedException(Provider,
                $"Brave's per-second rate limit was hit. {detail}", retryAfter ?? TimeSpan.FromSeconds(1)),
            BraveErrorCodes.QuotaLimited or BraveErrorCodes.UsageLimitExceeded or BraveErrorCodes.CreditExhausted =>
                new QuotaExceededException(Provider, $"The Brave plan's quota, usage limit or credit is used up. {detail}"),
            BraveErrorCodes.InvalidUrl => new InvalidSearchRequestException(Provider, $"Brave rejected the request. {detail}"),
            BraveErrorCodes.Internal => new ProviderUnavailableException(Provider, $"Brave reported an internal error. {detail}"),
            _ => MapStatus(status, retryAfter, detail),
        };
    }

    private static WebSearchException MapStatus(int status, TimeSpan? retryAfter, string detail) => status switch
    {
        401 or 403 => new AuthenticationFailedException(Provider, $"Brave rejected the credentials. {detail}"),
        402 => new QuotaExceededException(Provider, $"The Brave plan's quota or credit is used up. {detail}"),
        429 => new RateLimitedException(Provider, $"Brave is throttling requests. {detail}", retryAfter),
        404 => new ProviderConfigurationException(Provider, $"Brave returned HTTP 404. Check BraveOptions.BaseUri. {detail}"),
        408 or >= 500 => new ProviderUnavailableException(Provider, $"Brave is unavailable. {detail}"),
        _ => new InvalidSearchRequestException(Provider, $"Brave rejected the request. {detail}"),
    };

    private static string Describe(BraveError? error, int status, string? rawBody)
    {
        if (error is not null)
        {
            var text = $"(HTTP {status}, {error.Code ?? "no code"})";
            return string.IsNullOrWhiteSpace(error.Detail) ? text : $"{text} {error.Detail}";
        }

        return string.IsNullOrWhiteSpace(rawBody) ? $"(HTTP {status})" : $"(HTTP {status}) {Truncate(rawBody.Trim(), 200)}";
    }

    internal static BraveError? TryReadError(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
            return null;
        try
        {
            var response = JsonSerializer.Deserialize(body, BraveJsonContext.Default.BraveErrorResponse);
            return response?.Error;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Brave sends no <c>Retry-After</c>; <c>X-RateLimit-Reset</c> holds the seconds until each window resets,
    /// per-second window first (e.g. <c>1, 1419704</c>).
    /// </summary>
    internal static TimeSpan? RateLimitReset(IReadOnlyDictionary<string, IReadOnlyList<string>>? headers)
    {
        if (headers is null)
            return null;

        foreach (var (name, values) in headers)
        {
            if (!name.Equals("X-RateLimit-Reset", StringComparison.OrdinalIgnoreCase) || values.Count == 0)
                continue;

            var first = values[0].Split(',', 2)[0].Trim();
            return int.TryParse(first, NumberStyles.Integer, CultureInfo.InvariantCulture, out var seconds) && seconds >= 0
                ? TimeSpan.FromSeconds(seconds)
                : null;
        }

        return null;
    }

    private static string Truncate(string text, int max) => text.Length <= max ? text : text[..max] + "…";
}
