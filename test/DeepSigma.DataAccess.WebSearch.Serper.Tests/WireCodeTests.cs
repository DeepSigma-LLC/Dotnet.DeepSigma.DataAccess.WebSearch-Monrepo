using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Serper.Internal;
using Xunit;

namespace DeepSigma.DataAccess.WebSearch.Serper.Tests;

public class WireCodeTests
{
    [Theory]
    [InlineData(TimeRange.Day, "qdr:d")]
    [InlineData(TimeRange.Week, "qdr:w")]
    [InlineData(TimeRange.Month, "qdr:m")]
    [InlineData(TimeRange.Year, "qdr:y")]
    public void TimeRange_MapsToTbs(TimeRange range, string expected) => Assert.Equal(expected, range.SerperCode);

    [Theory]
    [InlineData(SerperTimeRange.Hour, "qdr:h")]
    [InlineData(SerperTimeRange.Day, "qdr:d")]
    [InlineData(SerperTimeRange.Week, "qdr:w")]
    [InlineData(SerperTimeRange.Month, "qdr:m")]
    [InlineData(SerperTimeRange.Year, "qdr:y")]
    public void SerperTimeRange_MapsToTbs(SerperTimeRange range, string expected) => Assert.Equal(expected, range.SerperCode);

    [Fact]
    public void UndefinedValues_Throw()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ((TimeRange)99).SerperCode);
        Assert.Throws<ArgumentOutOfRangeException>(() => ((SerperTimeRange)99).SerperCode);
    }
}
