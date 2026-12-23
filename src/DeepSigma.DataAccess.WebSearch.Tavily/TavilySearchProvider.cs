using System.Globalization;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Tavily.Internal;

namespace DeepSigma.DataAccess.WebSearch.Tavily;

/// <summary>
/// <see cref="IWebSearchProvider"/> backed by Tavily's Search API, so Tavily can be swapped with any other provider.
/// </summary>
/// <remarks>
/// <para>
/// See <see cref="TavilySearchOptions"/> for how the shared options map to Tavily parameters. Tavily has no paging:
/// pages after the first return no hits and send no request.
/// </para>
/// <para>
/// Each hit has <see cref="SearchHit.Provider"/> <c>tavily</c>, <see cref="SearchHit.Rank"/> from its position,
/// <see cref="SearchHit.Score"/> from Tavily's relevance score, <see cref="SearchHit.Snippet"/> from <c>content</c>,
/// <see cref="SearchHit.PublishedAt"/> from <c>published_date</c> (news topic), <see cref="SearchHit.Category"/> set to
/// the topic when one was given, <see cref="SearchHit.ThumbnailUrl"/> from <c>favicon</c> and
/// <see cref="SearchHit.ImageUrl"/> from the first image. <see cref="SearchHit.AdditionalData"/> holds <c>raw_content</c>,
/// <c>published_date</c>, <c>favicon</c>, <c>images</c> and <c>id</c> when present, and the first hit also carries the
/// response's <c>answer</c> and <c>request_id</c>.
/// </para>
/// </remarks>
/// <param name="client">The Tavily client to search with.</param>
public sealed class TavilySearchProvider(TavilyAPI client) : IWebSearchProvider
{
    private readonly TavilyAPI _client = client ?? throw new ArgumentNullException(nameof(client));

    /// <summary>Creates a provider with a standalone <see cref="TavilyAPI"/>.</summary>
    /// <param name="apiKey">Your Tavily key.</param>
    /// <param name="options">Other settings, or <see langword="null"/> for the defaults.</param>
    public TavilySearchProvider(string apiKey, TavilyOptions? options = null) : this(new TavilyAPI(apiKey, options))
    {
    }

    /// <inheritdoc/>
    public string Name => TavilyAPI.ProviderName;

    /// <inheritdoc/>
    public async Task<IReadOnlyList<SearchHit>> SearchAsync(string query, WebSearchOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);
        options ??= new WebSearchOptions();
        if (options.Page > 1)
            return [];

        var request = ToRequest(query, options);
        var response = await _client.Search.GetSearch(request, cancellationToken).ConfigureAwait(false);
        return ToHits(response, request.Topic, DateTimeOffset.UtcNow);
    }

    internal static TavilySearchRequest ToRequest(string query, WebSearchOptions options)
    {
        var tavily = options as TavilySearchOptions;
        var depth = tavily?.SearchDepth;
        var topic = tavily?.Topic;

        return new TavilySearchRequest(query)
        {
            SearchDepth = depth,
            Topic = topic,
            MaxResults = options.ResultsPerPage is { } count ? Math.Min(count, TavilySearchRequest.MaxResultsLimit) : null,
            TimeRange = options.TimeRange,
            Language = string.IsNullOrWhiteSpace(options.Language) ? null : options.Language.Trim(),
            Country = topic is null or TavilyTopic.General ? TavilyCountries.Resolve(options.Country) : null,
            SafeSearch = options.SafeSearch is { } safe && (depth?.SupportsSafeSearch ?? true) ? safe != SafeSearch.Off : null,
            IncludeAnswer = tavily?.IncludeAnswer,
            IncludeRawContent = tavily?.IncludeRawContent,
            ChunksPerSource = tavily?.ChunksPerSource,
            IncludeDomains = tavily?.IncludeDomains,
            ExcludeDomains = tavily?.ExcludeDomains,
            IncludeImages = tavily?.IncludeImages,
            IncludeFavicon = tavily?.IncludeFavicon,
            ExactMatch = tavily?.ExactMatch,
            StartDate = tavily?.StartDate,
            EndDate = tavily?.EndDate,
        };
    }

    internal static IReadOnlyList<SearchHit> ToHits(TavilySearchResponse? response, TavilyTopic? topic, DateTimeOffset now)
    {
        if (response is null)
            return [];

        var category = topic?.WireCode;
        var results = response.Results.Where(r => !string.IsNullOrWhiteSpace(r.Url)).ToList();
        return
        [
            .. results.Select((result, index) => ToHit(result, rank: index + 1, category, now,
                index == 0 ? response : null)),
        ];
    }

    internal static SearchHit ToHit(TavilySearchResult result, int rank, string? category, DateTimeOffset now, TavilySearchResponse? first = null)
    {
        Dictionary<string, object?> data = [];
        AddIfSet(data, "raw_content", result.RawContent);
        AddIfSet(data, "published_date", result.PublishedDate);
        AddIfSet(data, "favicon", result.Favicon);
        AddIfSet(data, "id", result.Id);
        if (result.Images is { Count: > 0 } images)
            data["images"] = images.AsReadOnly();
        if (first is not null)
        {
            AddIfSet(data, "answer", first.Answer);
            AddIfSet(data, "request_id", first.RequestId);
        }

        return new SearchHit(result.Url!, string.IsNullOrWhiteSpace(result.Title) ? null : result.Title, result.Content, TavilyAPI.ProviderName)
        {
            Rank = rank,
            Score = result.Score,
            PublishedAt = ParseDate(result.PublishedDate),
            RetrievedAt = now,
            Category = category,
            ThumbnailUrl = string.IsNullOrWhiteSpace(result.Favicon) ? null : result.Favicon,
            ImageUrl = result.Images.FirstOrDefault(i => !string.IsNullOrWhiteSpace(i.Url))?.Url,
            AdditionalData = data,
        };
    }

    /// <summary>Parses Tavily's <c>published_date</c> (RFC 1123, e.g. <c>Tue, 11 Mar 2025 17:00:00 GMT</c>, or ISO 8601).</summary>
    internal static DateTimeOffset? ParseDate(string? value) =>
        !string.IsNullOrWhiteSpace(value)
        && DateTimeOffset.TryParse(value.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var date)
            ? date
            : null;

    private static void AddIfSet(Dictionary<string, object?> data, string key, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            data[key] = value;
    }
}
