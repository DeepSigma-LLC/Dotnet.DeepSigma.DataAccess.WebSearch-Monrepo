using DeepSigma.DataAccess.WebSearch.Abstraction;

namespace DeepSigma.DataAccess.WebSearch.SerpApi;

/// <summary>
/// Search options for SerpApi: the shared <see cref="WebSearchOptions"/> plus SerpApi-only settings.
/// </summary>
/// <remarks>
/// How the shared options map to SerpApi (Google engine parameter names):
/// <list type="bullet">
///   <item><see cref="WebSearchOptions.Page"/> → <c>start</c> = (Page − 1) × page size (page size is
///     <see cref="WebSearchOptions.ResultsPerPage"/>, or 10 when unset).</item>
///   <item><see cref="WebSearchOptions.ResultsPerPage"/> → <c>num</c>. Google may return fewer results than asked.</item>
///   <item><see cref="WebSearchOptions.Language"/> → <c>hl</c>.</item>
///   <item><see cref="WebSearchOptions.Country"/> → <c>gl</c>.</item>
///   <item><see cref="WebSearchOptions.SafeSearch"/> → <c>safe</c>: <c>off</c> for Off, <c>active</c> for Moderate and Strict
///     (Google has no separate strict level).</item>
///   <item><see cref="WebSearchOptions.TimeRange"/> → <c>tbs=qdr:d|w|m|y</c>, for the <c>google</c> engine only; ignored for other engines.</item>
/// </list>
/// Other engines receive the same parameter names; engines that use different names ignore them. Use
/// <see cref="AdditionalParameters"/> for engine-specific parameters.
/// </remarks>
public sealed record SerpApiSearchOptions : WebSearchOptions
{
    /// <summary>The engine used when none is given: <c>google</c>.</summary>
    public const string DefaultEngine = "google";

    /// <summary>
    /// The SerpApi engine (<c>engine</c> parameter), e.g. <c>google</c>, <c>bing</c>, <c>duckduckgo</c>,
    /// <c>google_news</c>. Defaults to <c>google</c>.
    /// </summary>
    /// <exception cref="ArgumentException">The value is empty or whitespace.</exception>
    public string Engine
    {
        get;
        init => field = !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : throw new ArgumentException("Engine cannot be empty or whitespace.", nameof(Engine));
    } = DefaultEngine;

    /// <summary>
    /// Where the search should originate (<c>location</c> parameter), e.g. <c>Austin, Texas, United States</c>.
    /// Use a <c>canonical_name</c> from the Locations API for exact matches.
    /// </summary>
    public string? Location { get; init; }

    /// <summary>The device to emulate (<c>device</c> parameter). <see langword="null"/> uses SerpApi's default (desktop).</summary>
    public SerpApiDevice? Device { get; init; }

    /// <summary>
    /// <see langword="true"/> forces a fresh search (<c>no_cache=true</c>). Cached results (identical searches within
    /// an hour) are free; fresh ones cost a search credit.
    /// </summary>
    public bool? NoCache { get; init; }

    /// <summary>The Google domain to use (<c>google_domain</c>), e.g. <c>google.co.uk</c>. Google engines only.</summary>
    public string? GoogleDomain { get; init; }

    /// <summary>
    /// Extra raw query parameters sent as-is, e.g. <c>tbm=nws</c> or another engine's own parameters. A value here
    /// overrides the parameter of the same name produced from the other options. <c>api_key</c> cannot be set here.
    /// </summary>
    public IReadOnlyDictionary<string, string>? AdditionalParameters { get; init; }
}

/// <summary>The device SerpApi emulates for a search.</summary>
public enum SerpApiDevice
{
    /// <summary>A desktop browser (SerpApi's default).</summary>
    Desktop,

    /// <summary>A tablet browser.</summary>
    Tablet,

    /// <summary>A mobile browser.</summary>
    Mobile,
}
