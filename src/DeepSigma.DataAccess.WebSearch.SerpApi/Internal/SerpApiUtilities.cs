using System.Text.Json;
using DeepSigma.DataAccess.Web;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using Microsoft.Extensions.Logging;

namespace DeepSigma.DataAccess.WebSearch.SerpApi.Internal;

/// <summary>
/// Sends SerpApi requests and turns every failure into the shared <see cref="WebSearchException"/> family.
/// </summary>
internal sealed class SerpApiUtilities(IHttpApi http, SerpApiOptions options, ILogger logger)
{
    private const string Provider = SerpApiAPI.ProviderName;

    internal SerpApiOptions Options { get; } = options;

    private int TimeoutSeconds => (int)Math.Ceiling(Options.Timeout.TotalSeconds);

    /// <summary>
    /// Fetches <paramref name="url"/> and returns the raw JSON body after checking the status and SerpApi's in-body
    /// <c>error</c>. <see cref="SerpApiOptions.JsonLogger"/> receives every non-empty body, even failed ones.
    /// </summary>
    /// <param name="url">The full request URL (contains the key; never logged).</param>
    /// <param name="endpoint">The endpoint name, for logs and messages.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    internal async Task<string> GetJson(Uri url, string endpoint, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Accept.ParseAdd("application/json");

        HttpApiResponse response;
        try
        {
            response = await http.SendForResponseAsync(request, TimeoutSeconds, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is OperationCanceledException or TimeoutException && !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "SerpApi {Endpoint} request timed out after {Timeout}", endpoint, Options.Timeout);
            throw new ProviderUnavailableException(Provider,
                $"SerpApi did not answer within {Options.Timeout.TotalSeconds:0.#}s.", ex);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "SerpApi is unreachable");
            throw new ProviderUnavailableException(Provider, $"Could not reach SerpApi: {ex.Message}", ex);
        }

        if (!string.IsNullOrEmpty(response.Body))
            Options.JsonLogger?.Invoke(response.Body);

        if (!response.IsSuccess)
        {
            logger.LogWarning("SerpApi {Endpoint} returned HTTP {StatusCode}", endpoint, (int)response.StatusCode);
            var message = SerpApiResponseGuard.TryReadError(response.Body) ?? Truncate(response.Body, 200);
            throw SerpApiResponseGuard.ToException(message, response.StatusCode, response.RetryAfter);
        }

        if (string.IsNullOrWhiteSpace(response.Body))
            throw new ProviderResponseException(Provider, $"SerpApi returned an empty {endpoint} response.");

        SerpApiResponseGuard.Check(response.Body);
        return response.Body;
    }

    /// <summary>Fetches <paramref name="url"/> and parses it with <paramref name="parser"/>.</summary>
    internal async Task<T?> GetAPIData<T>(Uri url, string endpoint, Func<string, T?> parser, CancellationToken cancellationToken)
    {
        var json = await GetJson(url, endpoint, cancellationToken).ConfigureAwait(false);
        try
        {
            return parser(json);
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "Failed to parse the SerpApi {Endpoint} response", endpoint);
            throw new ProviderResponseException(Provider, $"SerpApi returned a {endpoint} response that is not valid JSON for this endpoint.", ex);
        }
    }

    private static string? Truncate(string? text, int max) =>
        string.IsNullOrWhiteSpace(text) ? null : text.Length <= max ? text : text[..max] + "…";
}
