namespace DeepSigma.DataAccess.WebSearch.Tavily;

/// <summary>
/// Settings for the Tavily client.
/// </summary>
/// <remarks>
/// Invalid values are rejected as soon as they are set (or bound from configuration), and <see cref="ApiKey"/>
/// is checked at startup when registered through
/// <see cref="ServiceCollectionExtensions.AddTavily(Microsoft.Extensions.DependencyInjection.IServiceCollection, System.Action{TavilyOptions})"/>.
/// The API key is never defaulted: read it from configuration or an environment variable such as
/// <c>TAVILY_API_KEY</c>.
/// </remarks>
public sealed class TavilyOptions
{
    /// <summary>The default Tavily endpoint, <c>https://api.tavily.com/</c>.</summary>
    public static readonly Uri DefaultBaseUri = new("https://api.tavily.com/");

    /// <summary>The largest per-request timeout accepted.</summary>
    public static readonly TimeSpan MaxTimeout = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Your Tavily API key (<c>tvly-...</c>), sent as <c>Authorization: Bearer</c>. Required; create one at
    /// <c>https://app.tavily.com</c>.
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
            : throw new ArgumentException("BaseUri must be an absolute URI, e.g. https://api.tavily.com/.", nameof(BaseUri));
    } = DefaultBaseUri;

    /// <summary>
    /// Per-request timeout. Defaults to 60 seconds; must be greater than zero and at most <see cref="MaxTimeout"/>.
    /// Crawl and Map requests can run up to their own server-side <c>timeout</c> (150 seconds by default), so raise
    /// this when you crawl large sites.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is out of range.</exception>
    public TimeSpan Timeout
    {
        get;
        set => field = value > TimeSpan.Zero && value <= MaxTimeout
            ? value
            : throw new ArgumentOutOfRangeException(nameof(Timeout), value, $"Timeout must be greater than zero and at most {MaxTimeout.TotalMinutes} minutes.");
    } = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Optional Tavily project id, sent as the <c>X-Project-ID</c> header so usage is tracked per project.
    /// <see langword="null"/> (the default) sends no header.
    /// </summary>
    public string? ProjectId
    {
        get;
        set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    /// <summary>
    /// Optional callback that receives every raw JSON response body before it is parsed (including error bodies),
    /// e.g. to capture test fixtures or log responses. Bodies never contain the API key.
    /// </summary>
    public Action<string>? JsonLogger { get; set; }

    /// <summary>Copies these settings onto <paramref name="target"/>.</summary>
    internal void CopyTo(TavilyOptions target)
    {
        target.ApiKey = ApiKey;
        target.BaseUri = BaseUri;
        target.Timeout = Timeout;
        target.ProjectId = ProjectId;
        target.JsonLogger = JsonLogger;
    }
}
