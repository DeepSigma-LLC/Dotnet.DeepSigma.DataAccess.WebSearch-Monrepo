namespace DeepSigma.DataAccess.WebSearch.Searxng;

/// <summary>
/// Connection settings for a SearXNG instance.
/// </summary>
/// <remarks>
/// Invalid values are rejected as soon as they are set (or bound from configuration), and
/// <see cref="BaseUri"/> is checked at startup when registered through
/// <see cref="ServiceCollectionExtensions.AddSearxng(Microsoft.Extensions.DependencyInjection.IServiceCollection, System.Action{SearxngOptions})"/>.
/// </remarks>
public sealed class SearxngOptions
{
    /// <summary>The largest per-request timeout accepted.</summary>
    public static readonly TimeSpan MaxTimeout = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Absolute base URI of the SearXNG instance, e.g. <c>http://localhost:8080</c>. Required.
    /// </summary>
    /// <exception cref="ArgumentException">The value is not an absolute URI.</exception>
    public Uri? BaseUri
    {
        get;
        set => field = value is null || value.IsAbsoluteUri
            ? value
            : throw new ArgumentException("BaseUri must be an absolute URI, e.g. http://localhost:8080.", nameof(BaseUri));
    }

    /// <summary>Per-request timeout. Defaults to 10 seconds; must be greater than zero and at most <see cref="MaxTimeout"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is out of range.</exception>
    public TimeSpan Timeout
    {
        get;
        set => field = value > TimeSpan.Zero && value <= MaxTimeout
            ? value
            : throw new ArgumentOutOfRangeException(nameof(Timeout), value, $"Timeout must be greater than zero and at most {MaxTimeout.TotalMinutes} minutes.");
    } = TimeSpan.FromSeconds(10);

    /// <summary>Path of the search endpoint. Defaults to <c>/search</c>; must start with <c>/</c>.</summary>
    /// <exception cref="ArgumentException">The value is empty or does not start with <c>/</c>.</exception>
    public string SearchPath
    {
        get;
        set => field = !string.IsNullOrWhiteSpace(value) && value.StartsWith('/')
            ? value
            : throw new ArgumentException("SearchPath must be a non-empty path starting with '/'.", nameof(SearchPath));
    } = "/search";

    /// <summary>Optional <c>User-Agent</c> header sent with every request.</summary>
    public string? UserAgent { get; set; }

    /// <summary>Copies these settings onto <paramref name="target"/>.</summary>
    internal void CopyTo(SearxngOptions target)
    {
        target.BaseUri = BaseUri;
        target.Timeout = Timeout;
        target.SearchPath = SearchPath;
        target.UserAgent = UserAgent;
    }
}
