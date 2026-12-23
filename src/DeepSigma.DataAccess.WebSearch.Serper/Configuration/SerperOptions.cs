namespace DeepSigma.DataAccess.WebSearch.Serper;

/// <summary>
/// Settings for the Serper client.
/// </summary>
/// <remarks>
/// Invalid values are rejected as soon as they are set (or bound from configuration), and <see cref="ApiKey"/>
/// is checked at startup when registered through
/// <see cref="ServiceCollectionExtensions.AddSerper(Microsoft.Extensions.DependencyInjection.IServiceCollection, System.Action{SerperOptions})"/>.
/// The API key is never defaulted: read it from configuration or an environment variable such as
/// <c>SERPER_API_KEY</c>.
/// </remarks>
public sealed class SerperOptions
{
    /// <summary>The default Serper endpoint, <c>https://google.serper.dev/</c>.</summary>
    public static readonly Uri DefaultBaseUri = new("https://google.serper.dev/");

    /// <summary>The largest per-request timeout accepted.</summary>
    public static readonly TimeSpan MaxTimeout = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Your Serper API key, sent in the <c>X-API-KEY</c> header. Required; sign up at <c>https://serper.dev</c>
    /// and copy the key from the dashboard's API Key page.
    /// </summary>
    /// <exception cref="ArgumentException">The value is empty or whitespace.</exception>
    public string? ApiKey
    {
        get;
        set => field = value is null || !string.IsNullOrWhiteSpace(value)
            ? value?.Trim()
            : throw new ArgumentException("ApiKey cannot be empty or whitespace.", nameof(ApiKey));
    }

    /// <summary>Absolute base URI of the API. Defaults to <see cref="DefaultBaseUri"/>; change it only for testing or a proxy.</summary>
    /// <exception cref="ArgumentException">The value is null or not an absolute URI.</exception>
    public Uri BaseUri
    {
        get;
        set => field = value is { IsAbsoluteUri: true }
            ? value
            : throw new ArgumentException("BaseUri must be an absolute URI, e.g. https://google.serper.dev/.", nameof(BaseUri));
    } = DefaultBaseUri;

    /// <summary>
    /// Per-request timeout. Defaults to 30 seconds (most answers are quick, but when Serper retries with Google a
    /// request can take a few seconds); must be greater than zero and at most <see cref="MaxTimeout"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is out of range.</exception>
    public TimeSpan Timeout
    {
        get;
        set => field = value > TimeSpan.Zero && value <= MaxTimeout
            ? value
            : throw new ArgumentOutOfRangeException(nameof(Timeout), value, $"Timeout must be greater than zero and at most {MaxTimeout.TotalMinutes} minutes.");
    } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Optional callback that receives every raw JSON response body before it is parsed, e.g. to capture test
    /// fixtures or log responses. The body never contains the API key.
    /// </summary>
    public Action<string>? JsonLogger { get; set; }

    /// <summary>Copies these settings onto <paramref name="target"/>.</summary>
    internal void CopyTo(SerperOptions target)
    {
        target.ApiKey = ApiKey;
        target.BaseUri = BaseUri;
        target.Timeout = Timeout;
        target.JsonLogger = JsonLogger;
    }
}
