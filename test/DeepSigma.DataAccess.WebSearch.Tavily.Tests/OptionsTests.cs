using Xunit;

namespace DeepSigma.DataAccess.WebSearch.Tavily.Tests;

public class OptionsTests
{
    [Fact]
    public void TavilyOptions_Defaults()
    {
        var options = new TavilyOptions();

        Assert.Null(options.ApiKey);
        Assert.Equal(new Uri("https://api.tavily.com/"), options.BaseUri);
        Assert.Equal(TimeSpan.FromSeconds(60), options.Timeout);
        Assert.Null(options.ProjectId);
    }

    [Fact]
    public void TavilyOptions_RejectsInvalidValues()
    {
        var options = new TavilyOptions();

        Assert.Throws<ArgumentException>(() => options.ApiKey = " ");
        Assert.Throws<ArgumentException>(() => options.BaseUri = new Uri("/relative", UriKind.Relative));
        Assert.Throws<ArgumentOutOfRangeException>(() => options.Timeout = TimeSpan.Zero);
        Assert.Throws<ArgumentOutOfRangeException>(() => options.Timeout = TimeSpan.FromMinutes(6));
    }

    [Fact]
    public void TavilyOptions_TrimsValues()
    {
        var options = new TavilyOptions { ApiKey = "  tvly-key ", ProjectId = "  " };

        Assert.Equal("tvly-key", options.ApiKey);
        Assert.Null(options.ProjectId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void SearchRequest_RequiresQuery(string? query) =>
        Assert.ThrowsAny<ArgumentException>(() => new TavilySearchRequest(query!));

    [Fact]
    public void SearchRequest_ValidatesRanges()
    {
        var request = new TavilySearchRequest(" q ");
        Assert.Equal("q", request.Query);

        Assert.Throws<ArgumentOutOfRangeException>(() => request with { MaxResults = 21 });
        Assert.Throws<ArgumentOutOfRangeException>(() => request with { MaxResults = -1 });
        Assert.Throws<ArgumentOutOfRangeException>(() => request with { ChunksPerSource = 0 });
        Assert.Throws<ArgumentOutOfRangeException>(() => request with { ChunksPerSource = 4 });
        Assert.Throws<ArgumentOutOfRangeException>(() => request with { MaxAgeHours = -2 });
        Assert.Throws<ArgumentOutOfRangeException>(() => request with { MaxAgeHours = 721 });
        Assert.Throws<ArgumentOutOfRangeException>(() => request with { IncludeDomains = [.. Enumerable.Repeat("a.com", 301)] });
        Assert.Throws<ArgumentOutOfRangeException>(() => request with { ExcludeDomains = [.. Enumerable.Repeat("a.com", 151)] });

        Assert.Equal(0, (request with { MaxResults = 0 }).MaxResults);
        Assert.Equal(-1, (request with { MaxAgeHours = -1 }).MaxAgeHours);
    }

    [Fact]
    public void ExtractRequest_ValidatesUrls()
    {
        Assert.Throws<ArgumentException>(() => new TavilyExtractRequest());
        Assert.Throws<ArgumentException>(() => new TavilyExtractRequest(Enumerable.Range(0, 21).Select(i => $"https://a.test/{i}")));
        Assert.Throws<ArgumentException>(() => new TavilyExtractRequest("https://a.test", " "));
        Assert.Equal(20, new TavilyExtractRequest(Enumerable.Range(0, 20).Select(i => $"https://a.test/{i}")).Urls.Count);

        var request = new TavilyExtractRequest("https://a.test");
        Assert.Throws<ArgumentOutOfRangeException>(() => request with { ChunksPerSource = 6 });
        Assert.Throws<ArgumentOutOfRangeException>(() => request with { Timeout = TimeSpan.FromSeconds(0.5) });
        Assert.Throws<ArgumentOutOfRangeException>(() => request with { Timeout = TimeSpan.FromSeconds(61) });
    }

    [Fact]
    public void SiteRequests_ValidateRanges()
    {
        Assert.ThrowsAny<ArgumentException>(() => new TavilyMapRequest(" "));
        var crawl = new TavilyCrawlRequest(" docs.tavily.com ");
        Assert.Equal("docs.tavily.com", crawl.Url);

        Assert.Throws<ArgumentOutOfRangeException>(() => crawl with { MaxDepth = 6 });
        Assert.Throws<ArgumentOutOfRangeException>(() => crawl with { MaxBreadth = 501 });
        Assert.Throws<ArgumentOutOfRangeException>(() => crawl with { Limit = 0 });
        Assert.Throws<ArgumentOutOfRangeException>(() => crawl with { Timeout = TimeSpan.FromSeconds(9) });
        Assert.Throws<ArgumentOutOfRangeException>(() => crawl with { Timeout = TimeSpan.FromSeconds(151) });
        Assert.Throws<ArgumentOutOfRangeException>(() => crawl with { ChunksPerSource = 0 });
    }

    [Fact]
    public void TavilySearchOptions_ValidatesChunks()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new TavilySearchOptions { ChunksPerSource = 4 });
        Assert.Throws<ArgumentOutOfRangeException>(() => new TavilySearchOptions { ResultsPerPage = 0 });
    }
}
