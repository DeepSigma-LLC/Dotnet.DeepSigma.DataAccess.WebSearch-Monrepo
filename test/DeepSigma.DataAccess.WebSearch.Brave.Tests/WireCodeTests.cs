using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Brave.Internal;
using Xunit;

namespace DeepSigma.DataAccess.WebSearch.Brave.Tests;

public class WireCodeTests
{
    [Theory]
    [InlineData(SafeSearch.Off, "off", "off")]
    [InlineData(SafeSearch.Moderate, "moderate", "strict")]
    [InlineData(SafeSearch.Strict, "strict", "strict")]
    public void SafeSearch_MapsToBraveCodes(SafeSearch level, string code, string imageCode)
    {
        Assert.Equal(code, level.BraveCode);
        Assert.Equal(imageCode, level.BraveImageCode);
    }

    [Theory]
    [InlineData(TimeRange.Day, "pd")]
    [InlineData(TimeRange.Week, "pw")]
    [InlineData(TimeRange.Month, "pm")]
    [InlineData(TimeRange.Year, "py")]
    public void TimeRange_MapsToFreshness(TimeRange range, string code) =>
        Assert.Equal(code, BraveFreshness.From(range).WireCode);

    [Fact]
    public void Freshness_CustomRange()
    {
        Assert.Equal("2022-04-01to2022-07-30", BraveFreshness.Between(new DateOnly(2022, 4, 1), new DateOnly(2022, 7, 30)).WireCode);
        Assert.Throws<ArgumentException>(() => BraveFreshness.Between(new DateOnly(2022, 7, 30), new DateOnly(2022, 4, 1)));
        Assert.Throws<InvalidOperationException>(() => default(BraveFreshness).WireCode);
    }

    [Theory]
    [InlineData(BraveUnits.Metric, "metric")]
    [InlineData(BraveUnits.Imperial, "imperial")]
    public void Units_MapToBraveCodes(BraveUnits units, string code) => Assert.Equal(code, units.BraveCode);

    [Fact]
    public void ResultFilter_JoinsFlagsInDocumentedOrder()
    {
        Assert.Equal("web", BraveResultFilter.Web.BraveCode);
        Assert.Equal("discussions,faq,infobox,news,query,videos,web,locations",
            (BraveResultFilter.Discussions | BraveResultFilter.Faq | BraveResultFilter.Infobox | BraveResultFilter.News
             | BraveResultFilter.Query | BraveResultFilter.Videos | BraveResultFilter.Web | BraveResultFilter.Locations).BraveCode);
    }

    [Fact]
    public void UndefinedValues_Throw()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ((SafeSearch)42).BraveCode);
        Assert.Throws<ArgumentOutOfRangeException>(() => ((BraveUnits)42).BraveCode);
        Assert.Throws<ArgumentOutOfRangeException>(() => ((BraveResultFilter)0).BraveCode);
        Assert.Throws<ArgumentOutOfRangeException>(() => ((BraveResultFilter)(1 << 20)).BraveCode);
        Assert.Throws<ArgumentOutOfRangeException>(() => BraveFreshness.From((TimeRange)42));
    }
}
