using DeepSigma.DataAccess.WebSearch.Abstraction;
using Xunit;
using static DeepSigma.DataAccess.WebSearch.SerpApi.Tests.TestConfig;

namespace DeepSigma.DataAccess.WebSearch.SerpApi.Tests;

public class SerpApiSearchProviderTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Name_IsSerpApi()
    {
        Assert.Equal("serpapi", new SerpApiSearchProvider("key").Name);
    }

    [Fact]
    public void ToHits_MapsOrganicResults()
    {
        var response = SearchData.GetGoogleSearchFromJson(ReadFixture("Search/google_coffee.json"));

        var hits = SerpApiSearchProvider.ToHits(response, "google", Now);

        Assert.Equal(3, hits.Count);
        var first = hits[0];
        Assert.Equal("https://en.wikipedia.org/wiki/Coffee", first.Url);
        Assert.Equal("Coffee - Wikipedia", first.Title);
        Assert.StartsWith("Coffee is a beverage", first.Snippet);
        Assert.Equal("serpapi", first.Provider);
        Assert.Equal("google", first.Engine);
        Assert.Equal(["google"], first.Engines);
        Assert.Equal(1, first.Rank);
        Assert.Equal("https://en.wikipedia.org › wiki › Coffee", first.DisplayUrl);
        Assert.Equal(Now, first.RetrievedAt);
        Assert.Equal("Wikipedia", first.AdditionalData["source"]);
        Assert.NotNull(first.AdditionalData["favicon"]);
        Assert.NotNull(first.AdditionalData["redirect_link"]);
        Assert.NotNull(first.AdditionalData["snippet_highlighted_words"]);
        Assert.IsType<Sitelinks>(first.AdditionalData["sitelinks"]);
        Assert.Null(first.PublishedAt);

        Assert.Equal(new DateTimeOffset(2023, 3, 3, 0, 0, 0, TimeSpan.Zero), hits[1].PublishedAt);
        Assert.Equal("Mar 3, 2023", hits[1].AdditionalData["date"]);
        Assert.Equal(Now.AddDays(-3), hits[2].PublishedAt);
    }

    [Fact]
    public void ToHits_SkipsResultsWithoutLink_AndFallsBackToIndexRank()
    {
        var response = new SerpApiSearchResponse
        {
            OrganicResults =
            [
                new OrganicResult { Title = "no link" },
                new OrganicResult { Link = "https://a.test", Title = " " },
            ],
        };

        var hit = Assert.Single(SerpApiSearchProvider.ToHits(response, "bing", Now));

        Assert.Equal("https://a.test", hit.Url);
        Assert.Null(hit.Title);
        Assert.Equal(1, hit.Rank);
        Assert.Equal("bing", hit.Engine);
        Assert.Empty(hit.AdditionalData);
    }

    [Fact]
    public void ToHits_Null_IsEmpty()
    {
        Assert.Empty(SerpApiSearchProvider.ToHits(null, "google", Now));
    }

    [Fact]
    public async Task SearchAsync_UsesEngineFromOptions_AndMapsHits()
    {
        var (client, handler) = Create(Json(ReadFixture("Search/bing_coffee.json")));
        var provider = new SerpApiSearchProvider(client);

        var hits = await provider.SearchAsync("Coffee", new SerpApiSearchOptions { Engine = "bing" }, TestContext.Current.CancellationToken);

        Assert.Equal(2, hits.Count);
        Assert.All(hits, h => Assert.Equal("bing", h.Engine));
        Assert.Contains("engine=bing", handler.Requests[0].RequestUri!.Query);
    }

    [Fact]
    public async Task SearchAsync_NoResults_ReturnsEmpty()
    {
        var (client, _) = Create(Json(ReadFixture("Search/google_no_results.json")));

        var hits = await new SerpApiSearchProvider(client).SearchAsync("nothing", cancellationToken: TestContext.Current.CancellationToken);

        Assert.Empty(hits);
    }

    [Fact]
    public async Task SearchAsync_PlainOptions_DefaultToGoogle()
    {
        var (client, handler) = Create(Json(ReadFixture("Search/google_coffee.json")));

        var hits = await new SerpApiSearchProvider(client).SearchAsync("Coffee", new WebSearchOptions { ResultsPerPage = 5 }, TestContext.Current.CancellationToken);

        Assert.All(hits, h => Assert.Equal("google", h.Engine));
        Assert.Contains("engine=google", handler.Requests[0].RequestUri!.Query);
        Assert.Contains("num=5", handler.Requests[0].RequestUri!.Query);
    }
}
