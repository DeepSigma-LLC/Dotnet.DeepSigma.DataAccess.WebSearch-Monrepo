using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.SerpApi.Internal;
using Xunit;

namespace DeepSigma.DataAccess.WebSearch.SerpApi.Tests;

public class QueryBuilderTests
{
    private static readonly Uri Base = new("https://serpapi.test/");

    private static string Build(string query, WebSearchOptions? options, string? engineOverride = null) =>
        SerpApiQueryBuilder.Apply(new SerpApiUrlBuilder(Base, "search.json", apiKey: null), query, options, engineOverride).BuildQuery();

    [Fact]
    public void Defaults_SendEngineAndQueryOnly()
    {
        Assert.Equal("engine=google&q=hello%20world", Build("hello world", null));
    }

    [Fact]
    public void SharedOptions_MapToGoogleParameters()
    {
        var options = new WebSearchOptions
        {
            Page = 3,
            ResultsPerPage = 20,
            Language = "EN",
            Country = "Us",
            SafeSearch = SafeSearch.Moderate,
            TimeRange = TimeRange.Week,
        };

        Assert.Equal("engine=google&q=coffee&num=20&start=40&hl=en&gl=us&safe=active&tbs=qdr%3Aw", Build("coffee", options));
    }

    [Fact]
    public void Page_WithoutResultsPerPage_UsesGooglePageSizeOfTen()
    {
        Assert.Equal("engine=google&q=q&start=10", Build("q", new WebSearchOptions { Page = 2 }));
    }

    [Fact]
    public void FirstPage_SendsNoStart()
    {
        Assert.DoesNotContain("start=", Build("q", new WebSearchOptions { Page = 1, ResultsPerPage = 50 }));
    }

    [Fact]
    public void TimeRange_IsIgnoredForOtherEngines()
    {
        var query = Build("q", new SerpApiSearchOptions { Engine = "bing", TimeRange = TimeRange.Day, SafeSearch = SafeSearch.Off });

        Assert.Equal("engine=bing&q=q&safe=off", query);
    }

    [Fact]
    public void SerpApiExtras_AreSent()
    {
        var options = new SerpApiSearchOptions
        {
            Location = "Austin, Texas, United States",
            Device = SerpApiDevice.Mobile,
            NoCache = true,
            GoogleDomain = "google.co.uk",
        };

        Assert.Equal(
            "engine=google&q=q&location=Austin%2C%20Texas%2C%20United%20States&device=mobile&no_cache=true&google_domain=google.co.uk",
            Build("q", options));
    }

    [Fact]
    public void AdditionalParameters_OverrideAndCannotSetApiKey()
    {
        var options = new SerpApiSearchOptions
        {
            Language = "en",
            AdditionalParameters = new Dictionary<string, string> { ["hl"] = "fr", ["tbm"] = "nws", ["api_key"] = "stolen" },
        };

        Assert.Equal("engine=google&q=q&hl=fr&tbm=nws", Build("q", options));
    }

    [Fact]
    public void EngineOverride_WinsOverOptions()
    {
        Assert.StartsWith("engine=google&", Build("q", new SerpApiSearchOptions { Engine = "bing" }, engineOverride: "google"));
    }

    [Fact]
    public void UrlBuilder_AppendsApiKeyLast()
    {
        var url = new SerpApiUrlBuilder(Base, "account.json", "k e/y").Add("a", "1").Build();

        Assert.Equal("https://serpapi.test/account.json?a=1&api_key=k%20e%2Fy", url.AbsoluteUri);
    }

    [Fact]
    public void UrlBuilder_WithoutParametersOrKey_IsBareEndpoint()
    {
        Assert.Equal("https://serpapi.test/locations.json", new SerpApiUrlBuilder(Base, "locations.json", null).Build().AbsoluteUri);
    }

    [Fact]
    public void EngineOption_RejectsBlank()
    {
        Assert.Throws<ArgumentException>(() => new SerpApiSearchOptions { Engine = " " });
    }
}
