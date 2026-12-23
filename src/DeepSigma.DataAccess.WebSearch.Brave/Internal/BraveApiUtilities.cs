using System.Diagnostics;
using System.Text.Json;
using DeepSigma.DataAccess.Web;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using Microsoft.Extensions.Logging;

namespace DeepSigma.DataAccess.WebSearch.Brave.Internal;

/// <summary>
/// Sends Brave requests: adds the <c>X-Subscription-Token</c> and other headers, maps failures to the shared
/// <see cref="WebSearchException"/> family, runs the response guard and parses the body.
/// </summary>
internal sealed class BraveApiUtilities(IHttpApi http, BraveOptions options, ILogger logger)
{
    private const string Provider = BraveSearchAPI.ProviderName;

    /// <summary>Fetches <paramref name="relativeUrl"/> (resolved against <see cref="BraveOptions.BaseUri"/>) and parses it.</summary>
    internal async Task<T> GetAPIData<T>(string relativeUrl, Func<string, T?> parser, CancellationToken cancellationToken)
        where T : class
    {
        var url = new Uri(options.BaseUri, relativeUrl);
        var stopwatch = Stopwatch.StartNew();

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Accept.ParseAdd("application/json");
        request.Headers.TryAddWithoutValidation("X-Subscription-Token", options.ApiKey);
        if (options.ApiVersion is { } version)
            request.Headers.TryAddWithoutValidation("Api-Version", version);
        if (!string.IsNullOrWhiteSpace(options.UserAgent))
            request.Headers.UserAgent.TryParseAdd(options.UserAgent);

        HttpApiResponse response;
        try
        {
            response = await http.SendForResponseAsync(request, TimeoutSeconds, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is OperationCanceledException or TimeoutException && !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Brave request timed out after {Timeout}", options.Timeout);
            throw new ProviderUnavailableException(Provider, $"Brave did not answer within {options.Timeout.TotalSeconds:0.#}s.", ex);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Brave is unreachable at {BaseUri}", options.BaseUri);
            throw new ProviderUnavailableException(Provider, $"Could not reach Brave at {options.BaseUri}: {ex.Message}", ex);
        }

        options.JsonLogger?.Invoke(response.Body);

        if (!response.IsSuccess)
        {
            logger.LogWarning("Brave returned HTTP {StatusCode} for {Endpoint}", (int)response.StatusCode, url.AbsolutePath);
            throw BraveErrorMapper.Map(response);
        }

        if (string.IsNullOrWhiteSpace(response.Body))
            throw new ProviderResponseException(Provider, "Brave returned an empty response.");

        BraveResponseGuard.Check(response.Body);

        T? result;
        try
        {
            result = parser(response.Body);
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "Failed to parse the Brave response from {Endpoint}", url.AbsolutePath);
            throw new ProviderResponseException(Provider, $"Brave returned a response from {url.AbsolutePath} that could not be parsed.", ex);
        }

        logger.LogDebug("Brave {Endpoint} completed in {ElapsedMs} ms", url.AbsolutePath, stopwatch.ElapsedMilliseconds);
        return result ?? throw new ProviderResponseException(Provider, "Brave returned an empty response.");
    }

    private int TimeoutSeconds => (int)Math.Ceiling(options.Timeout.TotalSeconds);
}
