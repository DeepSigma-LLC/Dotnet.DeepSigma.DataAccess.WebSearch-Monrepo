using System.Text;
using System.Text.Json;
using DeepSigma.DataAccess.Web;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using Microsoft.Extensions.Logging;

namespace DeepSigma.DataAccess.WebSearch.Serper.Internal;

/// <summary>
/// Sends Serper requests (POST with a JSON body, key in <c>X-API-KEY</c>) and turns every failure into the shared
/// <see cref="WebSearchException"/> family.
/// </summary>
internal sealed class SerperUtilities(IHttpApi http, SerperOptions options, ILogger logger)
{
    /// <summary>The header that carries the API key.</summary>
    internal const string ApiKeyHeader = "X-API-KEY";

    private const string Provider = SerperAPI.ProviderName;

    internal SerperOptions Options { get; } = options;

    private int TimeoutSeconds => (int)Math.Ceiling(Options.Timeout.TotalSeconds);

    /// <summary>
    /// Posts <paramref name="body"/> to <paramref name="endpoint"/> and returns the raw JSON after checking the status
    /// and Serper's error shape. <see cref="SerperOptions.JsonLogger"/> receives every non-empty body, even failed ones.
    /// </summary>
    internal async Task<string> PostJson(string endpoint, SerperRequest body, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(Options.BaseUri, endpoint))
        {
            Content = new StringContent(JsonSerializer.Serialize(body, SerperJsonContext.Default.SerperRequest), Encoding.UTF8, "application/json"),
        };
        request.Headers.Accept.ParseAdd("application/json");
        request.Headers.TryAddWithoutValidation(ApiKeyHeader, Options.ApiKey);

        HttpApiResponse response;
        try
        {
            response = await http.SendForResponseAsync(request, TimeoutSeconds, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is OperationCanceledException or TimeoutException && !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Serper {Endpoint} request timed out after {Timeout}", endpoint, Options.Timeout);
            throw new ProviderUnavailableException(Provider, $"Serper did not answer within {Options.Timeout.TotalSeconds:0.#}s.", ex);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Serper is unreachable");
            throw new ProviderUnavailableException(Provider, $"Could not reach Serper: {ex.Message}", ex);
        }

        if (!string.IsNullOrEmpty(response.Body))
            Options.JsonLogger?.Invoke(response.Body);

        if (!response.IsSuccess)
        {
            logger.LogWarning("Serper {Endpoint} returned HTTP {StatusCode}", endpoint, (int)response.StatusCode);
            var message = SerperResponseGuard.TryReadError(response.Body)?.Message ?? Truncate(response.Body, 200);
            throw SerperResponseGuard.ToException(message, response.StatusCode, response.RetryAfter);
        }

        if (string.IsNullOrWhiteSpace(response.Body))
            throw new ProviderResponseException(Provider, $"Serper returned an empty {endpoint} response.");

        SerperResponseGuard.Check(response.Body);
        return response.Body;
    }

    /// <summary>Posts the request and parses the response with <paramref name="parser"/>.</summary>
    internal async Task<T?> GetAPIData<T>(string endpoint, SerperRequest body, Func<string, T?> parser, CancellationToken cancellationToken)
    {
        var json = await PostJson(endpoint, body, cancellationToken).ConfigureAwait(false);
        try
        {
            return parser(json);
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "Failed to parse the Serper {Endpoint} response", endpoint);
            throw new ProviderResponseException(Provider, $"Serper returned a {endpoint} response that is not valid JSON for this endpoint.", ex);
        }
    }

    private static string? Truncate(string? text, int max)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;
        var trimmed = text.Trim();
        return trimmed.Length <= max ? trimmed : trimmed[..max] + "…";
    }
}
