namespace DeepSigma.DataAccess.WebSearch.Abstraction;

/// <summary>
/// Provider-neutral search options understood by every <see cref="IWebSearchProvider"/>.
/// </summary>
/// <remarks>
/// <para>
/// Every option is optional; leave it unset to use the provider's default. Providers map each option to their
/// own parameters on a best-effort basis and document any they cannot honor (for example, SearXNG has no
/// per-request page size). An option a provider cannot honor is ignored, never an error.
/// </para>
/// <para>
/// Providers expose their own extras through a derived record, e.g. <c>SearxngSearchOptions</c> adds
/// <c>Engines</c> and <c>Categories</c>. Code that must stay provider-agnostic passes a plain
/// <see cref="WebSearchOptions"/>; code that wants provider features passes the derived type.
/// </para>
/// </remarks>
public record WebSearchOptions
{
    /// <summary>The 1-based results page to return. Defaults to 1.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is less than 1.</exception>
    public int Page
    {
        get;
        init => field = value >= 1 ? value : throw new ArgumentOutOfRangeException(nameof(Page), value, "Page must be 1 or greater.");
    } = 1;

    /// <summary>
    /// How many results to return per page (1–100). Providers clamp this to their own maximum.
    /// <see langword="null"/> uses the provider's default.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is outside 1–100.</exception>
    public int? ResultsPerPage
    {
        get;
        init => field = value is null or (>= 1 and <= 100)
            ? value
            : throw new ArgumentOutOfRangeException(nameof(ResultsPerPage), value, "ResultsPerPage must be between 1 and 100.");
    }

    /// <summary>The ISO 639-1 language of the results, e.g. <c>en</c>. <see langword="null"/> uses the provider's default.</summary>
    public string? Language { get; init; }

    /// <summary>The ISO 3166-1 alpha-2 country to bias results toward, e.g. <c>us</c>. <see langword="null"/> uses the provider's default.</summary>
    public string? Country { get; init; }

    /// <summary>The safe-search level. <see langword="null"/> uses the provider's default.</summary>
    public SafeSearch? SafeSearch { get; init; }

    /// <summary>Only return pages from this recent period. <see langword="null"/> applies no time filter.</summary>
    public TimeRange? TimeRange { get; init; }
}

/// <summary>Safe-search filtering level.</summary>
public enum SafeSearch
{
    /// <summary>No filtering.</summary>
    Off,

    /// <summary>Filter explicit images and video; text results are mostly unfiltered.</summary>
    Moderate,

    /// <summary>Filter all explicit content.</summary>
    Strict,
}

/// <summary>A recent period to restrict results to.</summary>
public enum TimeRange
{
    /// <summary>The past 24 hours.</summary>
    Day,

    /// <summary>The past 7 days.</summary>
    Week,

    /// <summary>The past month.</summary>
    Month,

    /// <summary>The past year.</summary>
    Year,
}
