using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Tavily.Internal;
using Xunit;

namespace DeepSigma.DataAccess.WebSearch.Tavily.Tests;

public class WireCodeTests
{
    [Theory]
    [InlineData(TavilySearchDepth.Basic, "basic", true)]
    [InlineData(TavilySearchDepth.Advanced, "advanced", true)]
    [InlineData(TavilySearchDepth.Fast, "fast", false)]
    [InlineData(TavilySearchDepth.UltraFast, "ultra-fast", false)]
    public void SearchDepth(TavilySearchDepth depth, string code, bool safeSearch)
    {
        Assert.Equal(code, depth.WireCode);
        Assert.Equal(safeSearch, depth.SupportsSafeSearch);
    }

    [Theory]
    [InlineData(TavilyTopic.General, "general")]
    [InlineData(TavilyTopic.News, "news")]
    [InlineData(TavilyTopic.Finance, "finance")]
    public void Topic(TavilyTopic topic, string code) => Assert.Equal(code, topic.WireCode);

    [Theory]
    [InlineData(TavilyAnswerMode.Basic, "basic")]
    [InlineData(TavilyAnswerMode.Advanced, "advanced")]
    public void AnswerMode(TavilyAnswerMode mode, string code) => Assert.Equal(code, mode.WireCode);

    [Theory]
    [InlineData(TavilyContentFormat.Markdown, "markdown")]
    [InlineData(TavilyContentFormat.Text, "text")]
    public void ContentFormat(TavilyContentFormat format, string code) => Assert.Equal(code, format.WireCode);

    [Theory]
    [InlineData(TavilyExtractDepth.Basic, "basic")]
    [InlineData(TavilyExtractDepth.Advanced, "advanced")]
    public void ExtractDepth(TavilyExtractDepth depth, string code) => Assert.Equal(code, depth.WireCode);

    [Theory]
    [InlineData(TavilyDomainsMode.Restrict, "restrict")]
    [InlineData(TavilyDomainsMode.Prefer, "prefer")]
    public void DomainsMode(TavilyDomainsMode mode, string code) => Assert.Equal(code, mode.WireCode);

    [Theory]
    [InlineData(TimeRange.Day, "day")]
    [InlineData(TimeRange.Week, "week")]
    [InlineData(TimeRange.Month, "month")]
    [InlineData(TimeRange.Year, "year")]
    public void TimeRangeCode(TimeRange range, string code) => Assert.Equal(code, range.TavilyCode);

    [Fact]
    public void UndefinedValues_Throw()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ((TavilySearchDepth)99).WireCode);
        Assert.Throws<ArgumentOutOfRangeException>(() => ((TavilyTopic)99).WireCode);
        Assert.Throws<ArgumentOutOfRangeException>(() => ((TavilyAnswerMode)99).WireCode);
        Assert.Throws<ArgumentOutOfRangeException>(() => ((TavilyContentFormat)99).WireCode);
        Assert.Throws<ArgumentOutOfRangeException>(() => ((TavilyExtractDepth)99).WireCode);
        Assert.Throws<ArgumentOutOfRangeException>(() => ((TavilyDomainsMode)99).WireCode);
        Assert.Throws<ArgumentOutOfRangeException>(() => ((TimeRange)99).TavilyCode);
    }
}
