using System.Globalization;
using System.Net;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using Xunit;
using static DeepSigma.DataAccess.WebSearch.Tavily.Tests.TestConfig;

namespace DeepSigma.DataAccess.WebSearch.Tavily.Tests;

public class TavilySearchProviderTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static (TavilySearchProvider Provider, FakeHttpMessageHandler Handler) CreateProvider(string fixture)
    {
        var (client, handler) = Create(Json(ReadFixture(fixture)));
        return (new TavilySearchProvider(client), handler);
    }

    [Fact]
    public void Name_IsTavily() =>
        Assert.Equal("tavily", new TavilySearchProvider("tvly-key").Name);

    [Fact]
    public async Task SearchAsync_MapsHits()
    {
        var (provider, _) = CreateProvider("Search/search_messi.json");

        var hits = await provider.SearchAsync("Who is Leo Messi?", cancellationToken: Ct);

        Assert.Equal(3, hits.Count);
        Assert.Equal([1, 2, 3], hits.Select(h => h.Rank!.Value));
        Assert.All(hits, h => Assert.Equal("tavily", h.Provider));
        var first = hits[0];
        Assert.Equal("https://www.britannica.com/facts/Lionel-Messi", first.Url);
        Assert.Equal("Lionel Messi Facts | Britannica", first.Title);
        Assert.StartsWith("Lionel Messi, an Argentine footballer", first.Snippet);
        Assert.Equal(0.81025416, first.Score);
        Assert.Null(first.Category);
        Assert.Equal("https://britannica.com/favicon.png", first.ThumbnailUrl);
        Assert.Equal("https://cdn.britannica.com/messi.jpg", first.ImageUrl);
        Assert.StartsWith("# Lionel Messi", (string)first.AdditionalData["raw_content"]!);
        Assert.StartsWith("Lionel Messi, born in 1987", (string)first.AdditionalData["answer"]!);
        Assert.Equal("123e4567-e89b-12d3-a456-426614174111", first.AdditionalData["request_id"]);
        Assert.Equal("a3f9c2-04", first.AdditionalData["id"]);
        Assert.NotNull(first.AdditionalData["images"]);

        Assert.False(hits[1].AdditionalData.ContainsKey("answer"));
        Assert.Null(hits[1].ImageUrl);
        Assert.False(hits[2].AdditionalData.ContainsKey("raw_content"));
    }

    [Fact]
    public async Task SearchAsync_News_ParsesPublishedDateAndCategory()
    {
        var (provider, _) = CreateProvider("Search/search_news.json");

        var hits = await provider.SearchAsync("rates", new TavilySearchOptions { Topic = TavilyTopic.News }, Ct);

        Assert.Equal(2, hits.Count);
        Assert.Equal(new DateTimeOffset(2025, 3, 11, 17, 0, 0, TimeSpan.Zero), hits[0].PublishedAt);
        Assert.Equal("Tue, 11 Mar 2025 17:00:00 GMT", hits[0].AdditionalData["published_date"]);
        Assert.All(hits, h => Assert.Equal("news", h.Category));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(10)]
    public async Task SearchAsync_PageAfterFirst_ReturnsNothingWithoutRequest(int page)
    {
        var (provider, handler) = CreateProvider("Search/search_messi.json");

        var hits = await provider.SearchAsync("q", new WebSearchOptions { Page = page }, Ct);

        Assert.Empty(hits);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task SearchAsync_SendsMappedOptions()
    {
        var (provider, handler) = CreateProvider("Search/search_messi.json");

        await provider.SearchAsync("q", new WebSearchOptions
        {
            ResultsPerPage = 50,
            Language = "fr",
            Country = "FR",
            SafeSearch = SafeSearch.Strict,
            TimeRange = TimeRange.Month,
        }, Ct);

        var body = Body(handler.Bodies[0]);
        Assert.Equal(20, body.GetProperty("max_results").GetInt32());
        Assert.Equal("fr", body.GetProperty("language").GetString());
        Assert.Equal("france", body.GetProperty("country").GetString());
        Assert.True(body.GetProperty("safe_search").GetBoolean());
        Assert.Equal("month", body.GetProperty("time_range").GetString());
    }

    [Fact]
    public async Task SearchAsync_ProviderFailure_PropagatesSharedException()
    {
        var (client, _) = Create(Json("""{"detail":{"error":"Unauthorized: missing or invalid API key."}}""", HttpStatusCode.Unauthorized));

        await Assert.ThrowsAsync<AuthenticationFailedException>(() => new TavilySearchProvider(client).SearchAsync("q", cancellationToken: Ct));
    }

    [Fact]
    public async Task SearchAsync_BlankQuery_Throws()
    {
        var (provider, _) = CreateProvider("Search/search_messi.json");

        await Assert.ThrowsAnyAsync<ArgumentException>(() => provider.SearchAsync(" ", cancellationToken: Ct));
    }

    [Fact]
    public void ToRequest_Defaults_SendOnlyQuery()
    {
        var request = TavilySearchProvider.ToRequest("q", new WebSearchOptions());

        Assert.Equal(new TavilySearchRequest("q"), request);
    }

    [Theory]
    [InlineData(SafeSearch.Off, false)]
    [InlineData(SafeSearch.Moderate, true)]
    [InlineData(SafeSearch.Strict, true)]
    public void ToRequest_SafeSearch(SafeSearch level, bool expected) =>
        Assert.Equal(expected, TavilySearchProvider.ToRequest("q", new WebSearchOptions { SafeSearch = level }).SafeSearch);

    [Theory]
    [InlineData(TavilySearchDepth.Fast)]
    [InlineData(TavilySearchDepth.UltraFast)]
    public void ToRequest_SafeSearch_IgnoredForFastDepths(TavilySearchDepth depth) =>
        Assert.Null(TavilySearchProvider.ToRequest("q", new TavilySearchOptions { SearchDepth = depth, SafeSearch = SafeSearch.Strict }).SafeSearch);

    [Theory]
    [InlineData("us", null, "united states")]
    [InlineData("GB", TavilyTopic.General, "united kingdom")]
    [InlineData("south korea", null, "south korea")]
    [InlineData("XX", null, null)]
    [InlineData("US", TavilyTopic.News, null)]
    [InlineData("US", TavilyTopic.Finance, null)]
    public void ToRequest_Country(string country, TavilyTopic? topic, string? expected) =>
        Assert.Equal(expected, TavilySearchProvider.ToRequest("q", new TavilySearchOptions { Country = country, Topic = topic }).Country);

    [Fact]
    public void ToRequest_TavilyExtras()
    {
        var request = TavilySearchProvider.ToRequest("q", new TavilySearchOptions
        {
            ResultsPerPage = 7,
            SearchDepth = TavilySearchDepth.Advanced,
            Topic = TavilyTopic.Finance,
            IncludeAnswer = TavilyAnswerMode.Basic,
            IncludeRawContent = TavilyContentFormat.Markdown,
            ChunksPerSource = 2,
            IncludeDomains = ["sec.gov"],
            ExcludeDomains = ["reddit.com"],
            IncludeImages = true,
            IncludeFavicon = true,
            ExactMatch = true,
            StartDate = new DateOnly(2025, 1, 1),
            EndDate = new DateOnly(2025, 6, 30),
        });

        Assert.Equal(7, request.MaxResults);
        Assert.Equal(TavilySearchDepth.Advanced, request.SearchDepth);
        Assert.Equal(TavilyTopic.Finance, request.Topic);
        Assert.Equal(TavilyAnswerMode.Basic, request.IncludeAnswer);
        Assert.Equal(TavilyContentFormat.Markdown, request.IncludeRawContent);
        Assert.Equal(2, request.ChunksPerSource);
        Assert.Equal(["sec.gov"], request.IncludeDomains!);
        Assert.Equal(["reddit.com"], request.ExcludeDomains!);
        Assert.True(request.IncludeImages);
        Assert.True(request.IncludeFavicon);
        Assert.True(request.ExactMatch);
        Assert.Equal(new DateOnly(2025, 1, 1), request.StartDate);
        Assert.Equal(new DateOnly(2025, 6, 30), request.EndDate);
    }

    [Fact]
    public void ToHits_SkipsResultsWithoutUrl_AndRanksByPosition()
    {
        var response = new TavilySearchResponse
        {
            Results =
            [
                new TavilySearchResult { Url = " ", Title = "no url" },
                new TavilySearchResult { Url = "https://a.test", Title = "", Score = 0.5 },
                new TavilySearchResult { Url = "https://b.test", Title = "B" },
            ],
        };

        var hits = TavilySearchProvider.ToHits(response, null, DateTimeOffset.UnixEpoch);

        Assert.Equal(["https://a.test", "https://b.test"], hits.Select(h => h.Url));
        Assert.Equal([1, 2], hits.Select(h => h.Rank!.Value));
        Assert.Null(hits[0].Title);
        Assert.Equal(DateTimeOffset.UnixEpoch, hits[0].RetrievedAt);
        Assert.Empty(TavilySearchProvider.ToHits(null, null, DateTimeOffset.UnixEpoch));
    }

    [Theory]
    [InlineData("Tue, 11 Mar 2025 17:00:00 GMT", "2025-03-11T17:00:00+00:00")]
    [InlineData("2025-03-11T17:00:00Z", "2025-03-11T17:00:00+00:00")]
    [InlineData("2025-03-11", "2025-03-11T00:00:00+00:00")]
    [InlineData("not a date", null)]
    [InlineData(null, null)]
    public void ParseDate(string? value, string? expected) =>
        Assert.Equal(expected is null ? null : DateTimeOffset.Parse(expected, CultureInfo.InvariantCulture), TavilySearchProvider.ParseDate(value));
}
