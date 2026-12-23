using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Searxng.Internal;
using Xunit;

namespace DeepSigma.DataAccess.WebSearch.Searxng.Tests;

public class QueryBuilderTests
{
    [Fact]
    public void Build_SimpleQuery_ContainsEncodedQueryAndFormat()
    {
        var result = SearxngQueryBuilder.Build("test query", null);

        Assert.Contains("q=test%20query", result);
        Assert.Contains("format=json", result);
    }

    [Fact]
    public void Build_FirstPage_OmitsPageno()
    {
        Assert.DoesNotContain("pageno", SearxngQueryBuilder.Build("test", new WebSearchOptions { Page = 1 }));
    }

    [Fact]
    public void Build_LaterPage_ContainsPageno()
    {
        Assert.Contains("pageno=3", SearxngQueryBuilder.Build("test", new WebSearchOptions { Page = 3 }));
    }

    [Fact]
    public void Build_LanguageOnly_SendsLanguage()
    {
        Assert.Contains("language=en", SearxngQueryBuilder.Build("test", new WebSearchOptions { Language = "en" }));
    }

    [Fact]
    public void Build_LanguageAndCountry_SendsLanguageRegion()
    {
        var result = SearxngQueryBuilder.Build("test", new WebSearchOptions { Language = "en", Country = "us" });

        Assert.Contains("language=en-US", result);
    }

    [Fact]
    public void Build_CountryWithoutLanguage_IsIgnored()
    {
        Assert.DoesNotContain("language", SearxngQueryBuilder.Build("test", new WebSearchOptions { Country = "us" }));
    }

    [Theory]
    [InlineData(TimeRange.Day, "day")]
    [InlineData(TimeRange.Week, "week")]
    [InlineData(TimeRange.Month, "month")]
    [InlineData(TimeRange.Year, "year")]
    public void Build_TimeRange_MapsToSearxngToken(TimeRange range, string expected)
    {
        Assert.Contains($"time_range={expected}", SearxngQueryBuilder.Build("test", new WebSearchOptions { TimeRange = range }));
    }

    [Theory]
    [InlineData(SafeSearch.Off, "0")]
    [InlineData(SafeSearch.Moderate, "1")]
    [InlineData(SafeSearch.Strict, "2")]
    public void Build_SafeSearch_MapsToSearxngLevel(SafeSearch level, string expected)
    {
        Assert.Contains($"safesearch={expected}", SearxngQueryBuilder.Build("test", new WebSearchOptions { SafeSearch = level }));
    }

    [Fact]
    public void Build_ResultsPerPage_IsNotSent()
    {
        // SearXNG has no per-request page size.
        var result = SearxngQueryBuilder.Build("test", new WebSearchOptions { ResultsPerPage = 50 });

        Assert.DoesNotContain("50", result);
    }

    [Fact]
    public void Build_SearxngOptions_SendsCategoriesAndEngines()
    {
        var result = Uri.UnescapeDataString(SearxngQueryBuilder.Build("test",
            new SearxngSearchOptions { Categories = ["general", "news"], Engines = ["bing", "duckduckgo"] }));

        Assert.Contains("categories=general,news", result);
        Assert.Contains("engines=bing,duckduckgo", result);
    }

    [Fact]
    public void Build_WithoutOptionalParams_OmitsOptionalKeys()
    {
        var result = SearxngQueryBuilder.Build("test", new SearxngSearchOptions());

        Assert.DoesNotContain("pageno", result);
        Assert.DoesNotContain("language", result);
        Assert.DoesNotContain("time_range", result);
        Assert.DoesNotContain("safesearch", result);
        Assert.DoesNotContain("categories", result);
        Assert.DoesNotContain("engines", result);
    }
}
