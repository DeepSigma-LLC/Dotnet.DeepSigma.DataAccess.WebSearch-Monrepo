using System.Globalization;

namespace DeepSigma.DataAccess.WebSearch.Brave;

/// <summary>
/// Settings for the Brave Search API client.
/// </summary>
/// <remarks>
/// Invalid values are rejected as soon as they are set (or bound from configuration). <see cref="ApiKey"/> is
/// required and has no default: it is checked by the client constructors, and at startup when registered through
/// <see cref="ServiceCollectionExtensions.AddBraveSearch(Microsoft.Extensions.DependencyInjection.IServiceCollection, Action{BraveOptions})"/>.
/// </remarks>
public sealed class BraveOptions
{
    /// <summary>The default API root: <c>https://api.search.brave.com/res/v1/</c>.</summary>
    public static readonly Uri DefaultBaseUri = new("https://api.search.brave.com/res/v1/");

    /// <summary>The largest per-request timeout accepted.</summary>
    public static readonly TimeSpan MaxTimeout = TimeSpan.FromMinutes(5);

    /// <summary>
    /// The Brave Search API subscription token, sent as the <c>X-Subscription-Token</c> header. Required.
    /// Create one at <c>https://api-dashboard.search.brave.com/app/keys</c>.
    /// </summary>
    /// <remarks>
    /// <see langword="null"/> means "not set" (so <c>ApiKey = Environment.GetEnvironmentVariable(...)</c> fails with a
    /// clear message at validation time rather than here); an empty or whitespace key is rejected immediately.
    /// </remarks>
    /// <exception cref="ArgumentException">The value is empty or whitespace.</exception>
    public string? ApiKey
    {
        get;
        set => field = value is null
            ? null
            : !string.IsNullOrWhiteSpace(value)
                ? value.Trim()
                : throw new ArgumentException("ApiKey cannot be empty or whitespace.", nameof(ApiKey));
    }

    /// <summary>
    /// The API root that endpoint paths such as <c>web/search</c> are resolved against.
    /// Defaults to <see cref="DefaultBaseUri"/>. A trailing <c>/</c> is added when missing.
    /// </summary>
    /// <exception cref="ArgumentException">The value is null or not an absolute URI.</exception>
    public Uri BaseUri
    {
        get;
        set => field = value is { IsAbsoluteUri: true }
            ? value.AbsoluteUri.EndsWith('/') ? value : new Uri(value.AbsoluteUri + "/")
            : throw new ArgumentException("BaseUri must be an absolute URI, e.g. https://api.search.brave.com/res/v1/.", nameof(BaseUri));
    } = DefaultBaseUri;

    /// <summary>Per-request timeout. Defaults to 15 seconds; must be greater than zero and at most <see cref="MaxTimeout"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is out of range.</exception>
    public TimeSpan Timeout
    {
        get;
        set => field = value > TimeSpan.Zero && value <= MaxTimeout
            ? value
            : throw new ArgumentOutOfRangeException(nameof(Timeout), value, $"Timeout must be greater than zero and at most {MaxTimeout.TotalMinutes} minutes.");
    } = TimeSpan.FromSeconds(15);

    /// <summary>
    /// The most requests per second to send (1–1000). Defaults to 50, the capacity of Brave's Search plan.
    /// Requests are spaced <c>1 / RequestsPerSecond</c> apart, process-wide. Lower it if your plan allows fewer.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is outside 1–1000.</exception>
    public int RequestsPerSecond
    {
        get;
        set => field = value is >= 1 and <= 1000
            ? value
            : throw new ArgumentOutOfRangeException(nameof(RequestsPerSecond), value, "RequestsPerSecond must be between 1 and 1000.");
    } = 50;

    /// <summary>
    /// Optional <c>Api-Version</c> header (<c>YYYY-MM-DD</c>) to pin an API version. <see langword="null"/> uses the
    /// latest version of each endpoint.
    /// </summary>
    /// <exception cref="ArgumentException">The value is not a <c>YYYY-MM-DD</c> date.</exception>
    public string? ApiVersion
    {
        get;
        set => field = value is null || DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)
            ? value
            : throw new ArgumentException("ApiVersion must be a date in YYYY-MM-DD form, e.g. 2023-10-11.", nameof(ApiVersion));
    }

    /// <summary>Optional <c>User-Agent</c> header sent with every request.</summary>
    public string? UserAgent { get; set; }

    /// <summary>
    /// Optional callback that receives every raw JSON response body before it is parsed (including error bodies).
    /// Useful for logging or capturing test fixtures.
    /// </summary>
    public Action<string>? JsonLogger { get; set; }

    /// <summary>The minimum spacing between requests implied by <see cref="RequestsPerSecond"/>.</summary>
    internal TimeSpan MinInterval => TimeSpan.FromTicks(TimeSpan.TicksPerSecond / RequestsPerSecond);

    /// <summary>Copies these settings onto <paramref name="target"/>.</summary>
    internal void CopyTo(BraveOptions target)
    {
        target.ApiKey = ApiKey;
        target.BaseUri = BaseUri;
        target.Timeout = Timeout;
        target.RequestsPerSecond = RequestsPerSecond;
        target.ApiVersion = ApiVersion;
        target.UserAgent = UserAgent;
        target.JsonLogger = JsonLogger;
    }
}
