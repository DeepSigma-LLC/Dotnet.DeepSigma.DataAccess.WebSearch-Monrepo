using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Serper.Internal;
using Xunit;
using static DeepSigma.DataAccess.WebSearch.Serper.Tests.TestConfig;

namespace DeepSigma.DataAccess.WebSearch.Serper.Tests;

public class SerperSearchProviderTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SearchAsync_MapsOrganicResultsToHits()
    {
        var (client, _) = Create(Json(ReadFixture("Search/search_apple.json")));
        var provider = new SerperSearchProvider(client);

        var hits = await provider.SearchAsync("apple inc", cancellationToken: Ct);

        Assert.Equal("serper", provider.Name);
        Assert.Equal(4, hits.Count);
        Assert.All(hits, h =>
        {
            Assert.Equal("serper", h.Provider);
            Assert.Equal("google", h.Engine);
            Assert.Equal(["google"], h.Engines);
        });
        Assert.Equal([1, 2, 3, 4], hits.Select(h => h.Rank!.Value));

        var first = hits[0];
        Assert.Equal("https://www.apple.com/", first.Url);
        Assert.Equal("Apple", first.Title);
        Assert.IsAssignableFrom<IReadOnlyList<Sitelink>>(first.AdditionalData["sitelinks"]);
        Assert.Null(first.PublishedAt);

        Assert.IsAssignableFrom<IReadOnlyDictionary<string, string>>(hits[1].AdditionalData["attributes"]);
        Assert.Equal(new DateTimeOffset(2024, 3, 3, 0, 0, 0, TimeSpan.Zero), hits[2].PublishedAt);
        Assert.Equal("Mar 3, 2024", hits[2].AdditionalData["date"]);
        Assert.NotNull(hits[3].PublishedAt);
        Assert.Equal(4.6m, hits[3].AdditionalData["rating"]);
        Assert.Equal(1234, hits[3].AdditionalData["ratingCount"]);
    }

    [Fact]
    public async Task SearchAsync_SmallPages_RequestAllowedSizeAndTrim()
    {
        var (client, handler) = Create(Json(ReadFixture("Search/search_apple.json")));
        var provider = new SerperSearchProvider(client);

        // Page 2 of size 2 = results 3-4: Serper page 1 of 10, skip 2, take 2.
        var hits = await provider.SearchAsync("apple inc", new WebSearchOptions { Page = 2, ResultsPerPage = 2, SafeSearch = SafeSearch.Strict }, Ct);

        Assert.Equal("""{"q":"apple inc","num":10}""", handler.Requests[0].Body);
        Assert.Equal(["https://finance.yahoo.com/quote/AAPL/", "https://www.britannica.com/topic/Apple-Inc"], hits.Select(h => h.Url));
        Assert.Equal([3, 4], hits.Select(h => h.Rank!.Value));
    }

    [Fact]
    public async Task SearchAsync_KeepsSerperOptions()
    {
        var (client, handler) = Create(Json(ReadFixture("Search/search_no_results.json")));
        var provider = new SerperSearchProvider(client);

        var hits = await provider.SearchAsync("x", new SerperSearchOptions { Page = 3, ResultsPerPage = 10, Location = "Paris", Autocorrect = false }, Ct);

        Assert.Empty(hits);
        Assert.Equal("""{"q":"x","location":"Paris","num":10,"page":3,"autocorrect":false}""", handler.Requests[0].Body);
    }

    [Fact]
    public void ToHits_SkipsResultsWithoutLinks_AndKeepsUnmodeledFields()
    {
        var response = SearchData.GetSearchFromJson("""
            {"organic":[
              {"title":"no link","position":1},
              {"title":"","link":"https://a.test","position":2,"richSnippet":{"x":1}}
            ]}
            """);

        var hit = Assert.Single(SerperSearchProvider.ToHits(response, SerperPaging.Plan(1, null), 1, Now));

        Assert.Equal("https://a.test", hit.Url);
        Assert.Null(hit.Title);
        Assert.Equal(1, hit.Rank);
        Assert.Equal(2, hit.AdditionalData["position"]);
        Assert.True(hit.AdditionalData.ContainsKey("richSnippet"));
        Assert.Equal(Now, hit.RetrievedAt);
    }

    [Fact]
    public async Task SearchAsync_Errors_PropagateSharedFamily()
    {
        var (client, _) = Create(Json("""{"message":"Unauthorized.","statusCode":403}""", System.Net.HttpStatusCode.Forbidden));

        var ex = await Assert.ThrowsAsync<AuthenticationFailedException>(() => new SerperSearchProvider(client).SearchAsync("x", cancellationToken: Ct));
        Assert.Equal("serper", ex.Provider);
    }

    [Fact]
    public void Constructor_RequiresClient()
    {
        Assert.Throws<ArgumentNullException>(() => new SerperSearchProvider((SerperAPI)null!));
    }
}
