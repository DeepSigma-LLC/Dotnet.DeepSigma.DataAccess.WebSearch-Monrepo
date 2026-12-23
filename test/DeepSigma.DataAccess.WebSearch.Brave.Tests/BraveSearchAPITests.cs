using DeepSigma.DataAccess.WebSearch.Abstraction;
using Xunit;
using static DeepSigma.DataAccess.WebSearch.Brave.Tests.TestConfig;

namespace DeepSigma.DataAccess.WebSearch.Brave.Tests;

/// <summary>Request shape (URL, headers) for each endpoint, and argument validation.</summary>
public class BraveSearchAPITests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task WebSearch_SendsKeyHeaderAndQuery()
    {
        var (client, handler) = Create(Json(Fixture("Web/web_search.json")),
            new BraveOptions { ApiKey = TestKey, ApiVersion = "2023-10-11", UserAgent = "MyApp/1.0" });

        var response = await client.Web.GetWebSearch("hello world", cancellationToken: Ct);

        Assert.NotEmpty(response.Web!.Results);
        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("https://api.search.brave.com/res/v1/web/search?q=hello%20world", request.RequestUri!.AbsoluteUri);
        var headers = Assert.Single(handler.RequestHeaders);
        Assert.Equal(TestKey, headers["X-Subscription-Token"]);
        Assert.Equal("2023-10-11", headers["Api-Version"]);
        Assert.Contains("application/json", headers["Accept"]);
        Assert.Contains("MyApp/1.0", headers["User-Agent"]);
    }

    [Fact]
    public async Task WebSearch_SendsEveryParameter()
    {
        var (client, handler) = Create(Json("""{"type":"search"}"""));

        await client.Web.GetWebSearch("q", new BraveWebSearchParameters
        {
            Country = "DE",
            SearchLanguage = "de",
            UiLanguage = "de-DE",
            Count = 5,
            Offset = 2,
            SafeSearch = SafeSearch.Strict,
            Freshness = BraveFreshness.Between(new DateOnly(2024, 1, 1), new DateOnly(2024, 3, 31)),
            TextDecorations = false,
            Spellcheck = false,
            ResultFilter = BraveResultFilter.Web | BraveResultFilter.News,
            Goggles = ["https://example.com/a.goggle", "https://example.com/b.goggle"],
            Units = BraveUnits.Imperial,
            ExtraSnippets = true,
        }, Ct);

        Assert.Equal(
            "/res/v1/web/search?q=q&country=DE&search_lang=de&ui_lang=de-DE&count=5&offset=2&safesearch=strict" +
            "&freshness=2024-01-01to2024-03-31&text_decorations=false&spellcheck=false&result_filter=news%2Cweb" +
            "&goggles=https%3A%2F%2Fexample.com%2Fa.goggle&goggles=https%3A%2F%2Fexample.com%2Fb.goggle&units=imperial&extra_snippets=true",
            handler.Requests[0].RequestUri!.PathAndQuery);
    }

    [Fact]
    public async Task OtherEndpoints_UseTheirPathsAndParameters()
    {
        var (client, handler) = Create(() => Json("""{"type":"x","results":[]}"""));

        await client.News.GetNewsSearch("n", new BraveNewsSearchParameters { Count = 50, Freshness = BraveFreshness.PastDay, SafeSearch = SafeSearch.Off }, Ct);
        await client.Videos.GetVideoSearch("v", new BraveVideoSearchParameters { Offset = 9, Country = "ALL" }, Ct);
        await client.Images.GetImageSearch("i", new BraveImageSearchParameters { Count = 200, SafeSearch = SafeSearch.Moderate }, Ct);
        await client.Suggest.GetSuggestions("s", new BraveSuggestParameters { Count = 3, Language = "en", Rich = true }, Ct);
        await client.Spellcheck.GetSpellcheck("helo", new BraveSpellcheckParameters { Country = "US" }, Ct);

        string[] expected =
        [
            "/res/v1/news/search?q=n&count=50&safesearch=off&freshness=pd",
            "/res/v1/videos/search?q=v&country=ALL&offset=9",
            "/res/v1/images/search?q=i&count=200&safesearch=strict",
            "/res/v1/suggest/search?q=s&lang=en&count=3&rich=true",
            "/res/v1/spellcheck/search?q=helo&country=US",
        ];
        Assert.Equal(expected, handler.Requests.Select(r => r.RequestUri!.PathAndQuery));
    }

    [Fact]
    public async Task CustomBaseUri_IsUsed()
    {
        var (client, handler) = Create(Json("""{"type":"search"}"""),
            new BraveOptions { ApiKey = TestKey, BaseUri = new Uri("http://proxy.local/brave") });

        await client.Web.GetWebSearch("x", cancellationToken: Ct);

        Assert.Equal("http://proxy.local/brave/web/search?q=x", handler.Requests[0].RequestUri!.AbsoluteUri);
    }

    [Fact]
    public async Task JsonLogger_ReceivesRawBody()
    {
        string? logged = null;
        var (client, _) = Create(Json("""{"type":"spellcheck","results":[]}"""),
            new BraveOptions { ApiKey = TestKey, JsonLogger = json => logged = json });

        await client.Spellcheck.GetSpellcheck("x", cancellationToken: Ct);

        Assert.Equal("""{"type":"spellcheck","results":[]}""", logged);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task BlankQuery_Throws(string? query)
    {
        var (client, handler) = Create(Json("{}"));

        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Web.GetWebSearch(query!, cancellationToken: Ct));
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task TooLongQuery_Throws()
    {
        var (client, _) = Create(Json("{}"));

        await Assert.ThrowsAsync<ArgumentException>(() => client.News.GetNewsSearch(new string('a', 401), cancellationToken: Ct));
        await Assert.ThrowsAsync<ArgumentException>(() => client.Web.GetWebSearch(new string('a', 601), cancellationToken: Ct));
    }

    [Fact]
    public void Constructors_RequireApiKey()
    {
        Assert.Throws<ArgumentException>(() => new BraveSearchAPI(new HttpClient(), new BraveOptions()));
        Assert.ThrowsAny<ArgumentException>(() => new BraveSearchAPI("  "));
    }

    [Fact]
    public void StandaloneConstructor_CopiesOptionsAndSetsKey()
    {
        var shared = new BraveOptions { Timeout = TimeSpan.FromSeconds(30) };

        var client = new BraveSearchAPI("abc", shared);

        Assert.Equal("abc", client.Options.ApiKey);
        Assert.Equal(TimeSpan.FromSeconds(30), client.Options.Timeout);
        Assert.Null(shared.ApiKey);
    }
}
