using DeepSigma.DataAccess.WebSearch.Abstraction;
using Xunit;
using static DeepSigma.DataAccess.WebSearch.Brave.Tests.TestConfig;

namespace DeepSigma.DataAccess.WebSearch.Brave.Tests;

/// <summary>The adapter: shared option → query-string mapping and Brave result → <see cref="SearchHit"/> mapping.</summary>
public class BraveSearchProviderTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static async Task<string> QueryFor(WebSearchOptions? options)
    {
        var (client, handler) = Create(Json("""{"type":"search"}"""));
        await new BraveSearchProvider(client).SearchAsync("q", options, Ct);
        return Assert.Single(handler.Requests).RequestUri!.Query;
    }

    [Fact]
    public async Task DefaultOptions_OnlyDisableTextDecorations() =>
        Assert.Equal("?q=q&text_decorations=false", await QueryFor(null));

    [Fact]
    public async Task SharedOptions_MapToBraveParameters()
    {
        var query = await QueryFor(new WebSearchOptions
        {
            Page = 3,
            ResultsPerPage = 10,
            Language = "EN",
            Country = "us",
            SafeSearch = SafeSearch.Off,
            TimeRange = TimeRange.Week,
        });

        Assert.Equal("?q=q&country=US&search_lang=en&count=10&offset=2&safesearch=off&freshness=pw&text_decorations=false", query);
    }

    [Theory]
    [InlineData(50, "count=20")]
    [InlineData(20, "count=20")]
    [InlineData(1, "count=1")]
    public async Task ResultsPerPage_IsClampedToBraveMax(int perPage, string expected) =>
        Assert.Contains(expected, await QueryFor(new WebSearchOptions { ResultsPerPage = perPage }));

    [Fact]
    public async Task Page10_IsLastBravePage() =>
        Assert.Contains("offset=9", await QueryFor(new WebSearchOptions { Page = 10 }));

    [Fact]
    public async Task PageBeyondBraveLimit_ReturnsEmptyWithoutRequest()
    {
        var (client, handler) = Create(Json("""{"type":"search"}"""));

        var hits = await new BraveSearchProvider(client).SearchAsync("q", new WebSearchOptions { Page = 11 }, Ct);

        Assert.Empty(hits);
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData("pt", "br", "search_lang=pt-br")]
    [InlineData("pt", null, "search_lang=pt-pt")]
    [InlineData("zh", "TW", "search_lang=zh-hant")]
    [InlineData("zh", null, "search_lang=zh-hans")]
    [InlineData("no", null, "search_lang=nb")]
    [InlineData(null, "uk", "country=GB")]
    public async Task LanguageAndCountry_AreNormalized(string? language, string? country, string expected) =>
        Assert.Contains(expected, await QueryFor(new WebSearchOptions { Language = language, Country = country }));

    [Fact]
    public async Task BraveOptions_AddExtras_AndFreshnessOverridesTimeRange()
    {
        var query = await QueryFor(new BraveSearchOptions
        {
            TimeRange = TimeRange.Day,
            Freshness = BraveFreshness.PastYear,
            ResultFilter = BraveResultFilter.Web,
            ExtraSnippets = true,
            Spellcheck = false,
            TextDecorations = true,
            Units = BraveUnits.Metric,
            UiLanguage = "en-GB",
            Goggles = ["https://example.com/g"],
        });

        Assert.Equal(
            "?q=q&ui_lang=en-GB&freshness=py&text_decorations=true&spellcheck=false&result_filter=web" +
            "&goggles=https%3A%2F%2Fexample.com%2Fg&units=metric&extra_snippets=true", query);
    }

    [Fact]
    public async Task SearchAsync_MapsWebResultsToHits()
    {
        var (client, _) = Create(Json(Fixture("Web/web_search.json")));
        var provider = new BraveSearchProvider(client);

        var hits = await provider.SearchAsync("brave search", cancellationToken: Ct);

        Assert.Equal("brave", provider.Name);
        Assert.Equal(2, hits.Count); // web results only; news and videos are not hits
        Assert.Equal([1, 2], hits.Select(h => h.Rank!.Value));
        Assert.All(hits, h =>
        {
            Assert.Equal("brave", h.Provider);
            Assert.Equal("web", h.Category);
        });

        var first = hits[0];
        Assert.Equal("https://search.brave.com/", first.Url);
        Assert.Equal("Brave Search", first.Title);
        Assert.StartsWith("Search the web privately", first.Snippet);
        Assert.Equal("Brave", first.Author);
        Assert.Equal("search.brave.com", first.DisplayUrl);
        Assert.Equal("https://imgs.search.brave.com/thumb-brave.jpg", first.ThumbnailUrl);
        Assert.Equal(new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero), first.PublishedAt);
        Assert.Equal("November 30, 2026", first.AdditionalData["age"]);
        Assert.Equal("en", first.AdditionalData["language"]);
        Assert.Equal(true, first.AdditionalData["family_friendly"]);
        Assert.Equal("generic", first.AdditionalData["subtype"]);
        Assert.Equal("https://imgs.search.brave.com/favicon-brave.png", first.AdditionalData["favicon"]);
        var snippets = Assert.IsAssignableFrom<IReadOnlyList<string>>(first.AdditionalData["extra_snippets"]);
        Assert.Equal(2, snippets.Count);

        var second = hits[1];
        Assert.Equal("brave.com › search › api", second.DisplayUrl);
        Assert.NotNull(second.PublishedAt); // from "2 weeks ago"
        Assert.False(second.AdditionalData.ContainsKey("extra_snippets"));
    }

    [Fact]
    public void ToHit_SkipsUnsetFieldsAndBlankTitle()
    {
        var hit = BraveSearchProvider.ToHit(new BraveWebResult { Url = "https://example.com", Title = " " }, 7, DateTimeOffset.UtcNow);

        Assert.Equal(7, hit.Rank);
        Assert.Null(hit.Title);
        Assert.Null(hit.PublishedAt);
        Assert.Null(hit.DisplayUrl);
        Assert.Empty(hit.AdditionalData);
    }

    [Fact]
    public async Task ResultsWithoutUrl_AreSkipped_AndRanksStayContiguous()
    {
        var (client, _) = Create(Json("""
            {"type":"search","web":{"type":"search","results":[
              {"title":"a","url":"https://a.example"},
              {"title":"no url"},
              {"title":"b","url":"https://b.example"}
            ]}}
            """));

        var hits = await new BraveSearchProvider(client).SearchAsync("q", cancellationToken: Ct);

        Assert.Equal(["https://a.example", "https://b.example"], hits.Select(h => h.Url));
        Assert.Equal([1, 2], hits.Select(h => h.Rank!.Value));
    }

    [Fact]
    public async Task NoWebSection_ReturnsEmpty()
    {
        var (client, _) = Create(Json("""{"type":"search","query":{"original":"q"}}"""));

        Assert.Empty(await new BraveSearchProvider(client).SearchAsync("q", cancellationToken: Ct));
    }

    [Fact]
    public async Task Errors_PropagateAsSharedExceptions()
    {
        var (client, _) = Create(Json(Fixture("Errors/subscription_token_invalid.json"), System.Net.HttpStatusCode.UnprocessableEntity));

        await Assert.ThrowsAsync<AuthenticationFailedException>(() => new BraveSearchProvider(client).SearchAsync("q", cancellationToken: Ct));
    }
}
