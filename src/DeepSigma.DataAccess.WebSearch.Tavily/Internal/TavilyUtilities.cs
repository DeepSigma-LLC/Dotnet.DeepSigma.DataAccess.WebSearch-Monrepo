using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using DeepSigma.DataAccess.Web;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using Microsoft.Extensions.Logging;

namespace DeepSigma.DataAccess.WebSearch.Tavily.Internal;

/// <summary>
/// Sends Tavily requests (Bearer auth, JSON bodies) and turns every failure into the shared
/// <see cref="WebSearchException"/> family.
/// </summary>
internal sealed class TavilyUtilities(IHttpApi http, TavilyOptions options, ILogger logger)
{
    private const string Provider = TavilyAPI.ProviderName;

    internal TavilyOptions Options { get; } = options;

    private int TimeoutSeconds => (int)Math.Ceiling(Options.Timeout.TotalSeconds);

    /// <summary>POSTs <paramref name="body"/> as JSON to <paramref name="endpoint"/> and parses the response.</summary>
    internal Task<T?> PostAPIData<TBody, T>(string endpoint, TBody body, JsonTypeInfo<TBody> bodyType, Func<string, T?> parser, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(body, bodyType);
        return SendAPIData(HttpMethod.Post, endpoint, json, parser, cancellationToken);
    }

    /// <summary>GETs <paramref name="endpoint"/> and parses the response.</summary>
    internal Task<T?> GetAPIData<T>(string endpoint, Func<string, T?> parser, CancellationToken cancellationToken) =>
        SendAPIData(HttpMethod.Get, endpoint, jsonBody: null, parser, cancellationToken);

    private async Task<T?> SendAPIData<T>(HttpMethod method, string endpoint, string? jsonBody, Func<string, T?> parser, CancellationToken cancellationToken)
    {
        var json = await Send(method, endpoint, jsonBody, cancellationToken).ConfigureAwait(false);
        try
        {
            return parser(json);
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "Failed to parse the Tavily {Endpoint} response", endpoint);
            throw new ProviderResponseException(Provider, $"Tavily returned a {endpoint} response that is not valid JSON for this endpoint.", ex);
        }
    }

    /// <summary>
    /// Sends the request and returns the raw JSON body after checking the status and Tavily's error shape.
    /// <see cref="TavilyOptions.JsonLogger"/> receives every non-empty body, even failed ones.
    /// </summary>
    private async Task<string> Send(HttpMethod method, string endpoint, string? jsonBody, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, new Uri(Options.BaseUri, endpoint));
        request.Headers.Authorization = new("Bearer", Options.ApiKey);
        request.Headers.Accept.ParseAdd("application/json");
        if (Options.ProjectId is { } projectId)
            request.Headers.TryAddWithoutValidation("X-Project-ID", projectId);
        if (jsonBody is not null)
            request.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

        HttpApiResponse response;
        try
        {
            response = await http.SendForResponseAsync(request, TimeoutSeconds, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is OperationCanceledException or TimeoutException && !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Tavily {Endpoint} request timed out after {Timeout}", endpoint, Options.Timeout);
            throw new ProviderUnavailableException(Provider,
                $"Tavily did not answer within {Options.Timeout.TotalSeconds:0.#}s.", ex);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Tavily is unreachable");
            throw new ProviderUnavailableException(Provider, $"Could not reach Tavily: {ex.Message}", ex);
        }

        if (!string.IsNullOrEmpty(response.Body))
            Options.JsonLogger?.Invoke(response.Body);

        if (!response.IsSuccess)
        {
            logger.LogWarning("Tavily {Endpoint} returned HTTP {StatusCode}", endpoint, (int)response.StatusCode);
            var message = TavilyResponseGuard.TryReadError(response.Body) ?? Truncate(response.Body, 200);
            throw TavilyResponseGuard.ToException(message, response.StatusCode, response.RetryAfter);
        }

        if (string.IsNullOrWhiteSpace(response.Body))
            throw new ProviderResponseException(Provider, $"Tavily returned an empty {endpoint} response.");

        TavilyResponseGuard.Check(response.Body);
        return response.Body;
    }

    private static string? Truncate(string? text, int max) =>
        string.IsNullOrWhiteSpace(text) ? null : text.Length <= max ? text : text[..max] + "…";
}
