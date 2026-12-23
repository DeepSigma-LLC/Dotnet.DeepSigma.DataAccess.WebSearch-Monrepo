using DeepSigma.DataAccess.WebSearch.SerpApi.Internal;
using Xunit;

namespace DeepSigma.DataAccess.WebSearch.SerpApi.Tests;

public class DateParserTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("Mar 3, 2024", 2024, 3, 3)]
    [InlineData("2024-03-03", 2024, 3, 3)]
    [InlineData("March 3, 2024", 2024, 3, 3)]
    public void Absolute(string text, int y, int m, int d)
    {
        Assert.Equal(new DateTimeOffset(y, m, d, 0, 0, 0, TimeSpan.Zero), SerpApiDateParser.TryParse(text, Now));
    }

    [Theory]
    [InlineData("3 days ago", -3 * 24 * 60)]
    [InlineData("1 hour ago", -60)]
    [InlineData("45 mins ago", -45)]
    [InlineData("2 weeks ago", -14 * 24 * 60)]
    [InlineData("yesterday", -24 * 60)]
    public void Relative(string text, int minutes)
    {
        Assert.Equal(Now.AddMinutes(minutes), SerpApiDateParser.TryParse(text, Now));
    }

    [Fact]
    public void Relative_MonthsAndYears()
    {
        Assert.Equal(Now.AddMonths(-2), SerpApiDateParser.TryParse("2 months ago", Now));
        Assert.Equal(Now.AddYears(-1), SerpApiDateParser.TryParse("1 year ago", Now));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("LIVE")]
    [InlineData("some time ago")]
    public void Unrecognized_IsNull(string? text)
    {
        Assert.Null(SerpApiDateParser.TryParse(text, Now));
    }
}
