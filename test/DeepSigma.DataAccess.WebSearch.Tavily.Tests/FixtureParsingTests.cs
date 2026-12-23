using Xunit;
using static DeepSigma.DataAccess.WebSearch.Tavily.Tests.TestConfig;

namespace DeepSigma.DataAccess.WebSearch.Tavily.Tests;

/// <summary>Parses the saved responses under <c>Data/</c> (see <c>Data/README.md</c> for where they come from).</summary>
public class FixtureParsingTests
{
    [Fact]
    public void Search_ParsesEveryField()
    {
        var response = SearchData.GetSearchFromJson(ReadFixture("Search/search_messi.json"));

        Assert.NotNull(response);
        Assert.False(string.IsNullOrEmpty(response.Query));
        Assert.False(string.IsNullOrEmpty(response.Answer));
        Assert.NotEmpty(response.Images);
        Assert.All(response.Images, i => Assert.StartsWith("http", i.Url));
        Assert.True(response.ResponseTime > 0);
        Assert.True(response.Usage!.Credits >= 1);
        Assert.False(string.IsNullOrEmpty(response.RequestId));
        Assert.Equal("general", response.AutoParameters!["topic"].GetString());

        Assert.NotEmpty(response.Results);
        Assert.All(response.Results, r =>
        {
            Assert.StartsWith("http", r.Url);
            Assert.False(string.IsNullOrEmpty(r.Title));
            Assert.False(string.IsNullOrEmpty(r.Content));
            Assert.InRange(r.Score!.Value, 0, 1);
        });
        Assert.Equal(response.Results.OrderByDescending(r => r.Score).Select(r => r.Url), response.Results.Select(r => r.Url));
        Assert.False(string.IsNullOrEmpty(response.Results[0].RawContent));
        Assert.False(string.IsNullOrEmpty(response.Results[0].Favicon));
        Assert.False(string.IsNullOrEmpty(response.Results[0].Id));
    }

    [Fact]
    public void NewsSearch_HasPublishedDates()
    {
        var response = SearchData.GetSearchFromJson(ReadFixture("Search/search_news.json"));

        Assert.NotNull(response);
        Assert.NotEmpty(response.Results);
        Assert.All(response.Results, r => Assert.NotNull(TavilySearchProvider.ParseDate(r.PublishedDate)));
        Assert.All(response.Images, i => Assert.Null(i.Description));
        Assert.Null(response.Usage);
    }

    [Fact]
    public void NoResults_ParsesAsEmpty()
    {
        var response = SearchData.GetSearchFromJson(ReadFixture("Search/search_no_results.json"));

        Assert.NotNull(response);
        Assert.Empty(response.Results);
        Assert.Empty(response.Images);
        Assert.True(response.AdditionalData!.ContainsKey("follow_up_questions"));
    }

    [Fact]
    public void Extract_ParsesResultsAndFailures()
    {
        var response = ExtractData.GetExtractFromJson(ReadFixture("Extract/extract_partial.json"));

        Assert.NotNull(response);
        Assert.NotEmpty(response.Results);
        Assert.All(response.Results, r =>
        {
            Assert.StartsWith("http", r.Url);
            Assert.False(string.IsNullOrEmpty(r.RawContent));
        });
        Assert.Contains(response.Results, r => r.Images.Count > 0);
        var failure = Assert.Single(response.FailedResults);
        Assert.StartsWith("http", failure.Url);
        Assert.False(string.IsNullOrEmpty(failure.Error));
        Assert.True(response.ResponseTime > 0);
    }

    [Fact]
    public void Crawl_Parses()
    {
        var response = CrawlData.GetCrawlFromJson(ReadFixture("Crawl/crawl_docs.json"));

        Assert.NotNull(response);
        Assert.False(string.IsNullOrEmpty(response.BaseUrl));
        Assert.NotEmpty(response.Results);
        Assert.All(response.Results, r =>
        {
            Assert.StartsWith("http", r.Url);
            Assert.False(string.IsNullOrEmpty(r.RawContent));
        });
        Assert.NotNull(response.Usage);
    }

    [Fact]
    public void Map_Parses()
    {
        var response = MapData.GetMapFromJson(ReadFixture("Map/map_docs.json"));

        Assert.NotNull(response);
        Assert.False(string.IsNullOrEmpty(response.BaseUrl));
        Assert.NotEmpty(response.Results);
        Assert.All(response.Results, u => Assert.StartsWith("http", u));
    }

    [Fact]
    public void Usage_Parses()
    {
        var response = UsageData.GetUsageFromJson(ReadFixture("Usage/usage.json"));

        Assert.NotNull(response);
        Assert.NotNull(response.Key!.Usage);
        Assert.NotNull(response.Key.SearchUsage);
        Assert.False(string.IsNullOrEmpty(response.Account!.CurrentPlan));
        Assert.True(response.Account.PlanLimit > 0);
        Assert.Equal(response.Account.PlanLimit - response.Account.PlanUsage, response.Account.PlanCreditsLeft);
    }

    [Fact]
    public void Usage_UnlimitedKey_HasNullLimit()
    {
        var response = UsageData.GetUsageFromJson("""{"key":{"usage":3,"limit":null},"account":{"current_plan":"Researcher"}}""");

        Assert.Null(response!.Key!.Limit);
        Assert.Null(response.Account!.PlanCreditsLeft);
    }
}
