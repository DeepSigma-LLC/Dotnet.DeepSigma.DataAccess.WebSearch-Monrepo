using System.Text.Json;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Serper.Internal;

namespace DeepSigma.DataAccess.WebSearch.Serper;

/// <summary>
/// <see cref="IWebSearchProvider"/> backed by Serper's Google web search, so Serper can be swapped with any other provider.
/// </summary>
/// <remarks>
/// <para>
/// Returns the organic results of <c>/search</c>. See <see cref="SerperSearchOptions"/> for how the shared options map
/// to Serper; <see cref="WebSearchOptions.SafeSearch"/> is ignored because Serper has no safe-search parameter. Since
/// Serper only accepts page sizes of 10, 20, 30, 40, 50 or 100, the provider requests the smallest size that covers the
/// wanted page and trims the hits to <see cref="WebSearchOptions.ResultsPerPage"/>.
/// </para>
/// <para>
/// Each hit has <see cref="SearchHit.Provider"/> <c>serper</c>, <see cref="SearchHit.Engine"/> <c>google</c>,
/// <see cref="SearchHit.Rank"/> from <c>position</c> (offset by the page), and <see cref="SearchHit.PublishedAt"/> parsed
/// from <c>date</c> when it is recognizable. Other Serper fields (<c>date</c>, <c>sitelinks</c>, <c>attributes</c>,
/// <c>rating</c>, <c>ratingCount</c>, and anything unmodeled) are in <see cref="SearchHit.AdditionalData"/>.
/// </para>
/// </remarks>
/// <param name="client">The Serper client to search with.</param>
public sealed class SerperSearchProvider(SerperAPI client) : IWebSearchProvider
{
    /// <summary>The engine reported on every hit.</summary>
    public const string EngineName = "google";

    private readonly SerperAPI _client = client ?? throw new ArgumentNullException(nameof(client));

    /// <summary>Creates a provider with a standalone <see cref="SerperAPI"/>.</summary>
    /// <param name="apiKey">Your Serper key.</param>
    /// <param name="options">Other settings, or <see langword="null"/> for the defaults.</param>
    public SerperSearchProvider(string apiKey, SerperOptions? options = null) : this(new SerperAPI(apiKey, options))
    {
    }

    /// <inheritdoc/>
    public string Name => SerperAPI.ProviderName;

    /// <inheritdoc/>
    public async Task<IReadOnlyList<SearchHit>> SearchAsync(string query, WebSearchOptions? options = null, CancellationToken cancellationToken = default)
    {
        options ??= new WebSearchOptions();
        var plan = SerperPaging.Plan(options.Page, options.ResultsPerPage);
        var native = options with { Page = plan.Page, ResultsPerPage = plan.Num };

        var response = await _client.Search.GetSearch(query, native, cancellationToken).ConfigureAwait(false);
        var firstRank = (options.Page - 1) * (options.ResultsPerPage ?? 10) + 1;
        return ToHits(response, plan, firstRank, DateTimeOffset.UtcNow);
    }

    internal static IReadOnlyList<SearchHit> ToHits(SerperSearchResponse? response, SerperPaging plan, int firstRank, DateTimeOffset now)
    {
        if (response is null)
            return [];

        var results = response.Organic.Where(r => !string.IsNullOrWhiteSpace(r.Link)).Skip(plan.Skip);
        if (plan.Take is { } take)
            results = results.Take(take);

        // Serper's position counts within its own page; the shared rank counts from the first result overall.
        return [.. results.Select((r, index) => ToHit(r, rank: firstRank + index, now))];
    }

    internal static SearchHit ToHit(OrganicResult result, int rank, DateTimeOffset now)
    {
        Dictionary<string, object?> data = [];
        if (!string.IsNullOrWhiteSpace(result.Date))
            data["date"] = result.Date;
        if (result.Position is { } position)
            data["position"] = position;
        if (result.Sitelinks is { Count: > 0 } sitelinks)
            data["sitelinks"] = sitelinks.AsReadOnly();
        if (result.Attributes is { Count: > 0 } attributes)
            data["attributes"] = attributes.AsReadOnly();
        if (result.Rating is { } rating)
            data["rating"] = rating;
        if (result.RatingCount is { } ratingCount)
            data["ratingCount"] = ratingCount;
        foreach (var (key, value) in result.AdditionalData ?? new Dictionary<string, JsonElement>())
            data.TryAdd(key, value);

        return new SearchHit(result.Link!, string.IsNullOrWhiteSpace(result.Title) ? null : result.Title, result.Snippet, SerperAPI.ProviderName)
        {
            Rank = rank,
            Engine = EngineName,
            Engines = [EngineName],
            PublishedAt = SerperDateParser.TryParse(result.Date, now),
            RetrievedAt = now,
            AdditionalData = data,
        };
    }
}
