using System.Text.Json;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Serper.Internal;
using Xunit;

namespace DeepSigma.DataAccess.WebSearch.Serper.Tests;

public class RequestMappingTests
{
    private static string Body(string query, WebSearchOptions? options, bool paged = true) =>
        JsonSerializer.Serialize(SerperRequest.From(query, options, paged), SerperJsonContext.Default.SerperRequest);

    [Fact]
    public void Defaults_SendOnlyQuery()
    {
        Assert.Equal("""{"q":"coffee"}""", Body("  coffee ", null));
        Assert.Equal("""{"q":"coffee"}""", Body("coffee", new WebSearchOptions { Page = 1 }));
    }

    [Fact]
    public void SharedOptions_Map()
    {
        var body = Body("coffee", new WebSearchOptions
        {
            Page = 3, ResultsPerPage = 10, Language = " DE ", Country = "AT", TimeRange = TimeRange.Year, SafeSearch = SafeSearch.Strict,
        });

        Assert.Equal("""{"q":"coffee","gl":"at","hl":"de","num":10,"page":3,"tbs":"qdr:y"}""", body);
    }

    [Fact]
    public void SafeSearch_IsIgnored()
    {
        Assert.Equal("""{"q":"x"}""", Body("x", new WebSearchOptions { SafeSearch = SafeSearch.Off }));
    }

    [Fact]
    public void SerperExtras_Map()
    {
        var body = Body("coffee", new SerperSearchOptions
        {
            Location = " Austin, Texas, United States ", Autocorrect = true, Freshness = SerperTimeRange.Hour, TimeRange = TimeRange.Year,
        });

        Assert.Equal("""{"q":"coffee","location":"Austin, Texas, United States","tbs":"qdr:h","autocorrect":true}""", body);
    }

    [Fact]
    public void RawTbs_OverridesTimeFilters()
    {
        var body = Body("x", new SerperSearchOptions { Tbs = "cdr:1,cd_min:1/1/2024", Freshness = SerperTimeRange.Hour, TimeRange = TimeRange.Day });

        Assert.Contains("\"tbs\":\"cdr:1,cd_min:1/1/2024\"", body);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(1, 10)]
    [InlineData(10, 10)]
    [InlineData(11, 20)]
    [InlineData(25, 30)]
    [InlineData(45, 50)]
    [InlineData(51, 100)]
    [InlineData(100, 100)]
    public void ResultsPerPage_RoundsUpToAllowedSize(int? size, int? expected)
    {
        Assert.Equal(expected, SerperRequest.RoundUpPageSize(size));
    }

    [Fact]
    public void Unpaged_DropsPagingAndFilters()
    {
        var body = Body("x", new SerperSearchOptions { Page = 2, ResultsPerPage = 5, TimeRange = TimeRange.Day, Autocorrect = false, Country = "us" }, paged: false);

        Assert.Equal("""{"q":"x","gl":"us"}""", body);
    }

    [Theory]
    [InlineData(1, null, 1, null, 0, null)]
    [InlineData(4, null, 4, null, 0, null)]
    [InlineData(1, 10, 1, 10, 0, 10)]
    [InlineData(3, 10, 3, 10, 0, 10)]
    [InlineData(1, 5, 1, 10, 0, 5)]
    [InlineData(2, 5, 1, 10, 5, 5)]
    [InlineData(3, 5, 2, 10, 0, 5)]
    [InlineData(2, 20, 2, 20, 0, 20)]
    [InlineData(2, 15, 1, 30, 15, 15)]
    [InlineData(4, 3, 1, 20, 9, 3)]
    [InlineData(2, 100, 2, 100, 0, 100)]
    public void Paging_PicksAPageThatHoldsTheWindow(int page, int? size, int serperPage, int? num, int skip, int? take)
    {
        Assert.Equal(new SerperPaging(serperPage, num, skip, take), SerperPaging.Plan(page, size));
    }

    [Fact]
    public void Paging_AlwaysStartsAtTheWantedResult()
    {
        for (var page = 1; page <= 30; page++)
        {
            for (var size = 1; size <= 100; size++)
            {
                var plan = SerperPaging.Plan(page, size);
                var num = plan.Num!.Value;

                Assert.Contains(num, SerperSearchOptions.AllowedPageSizes);
                Assert.Equal((page - 1) * size, (plan.Page - 1) * num + plan.Skip);
                Assert.Equal(size, plan.Take);
                Assert.True(plan.Skip + size <= num || num == 100, $"page {page}, size {size}: window does not fit {num}");
            }
        }
    }
}
