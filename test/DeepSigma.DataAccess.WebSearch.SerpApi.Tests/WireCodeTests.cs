using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.SerpApi.Internal;
using Xunit;

namespace DeepSigma.DataAccess.WebSearch.SerpApi.Tests;

public class WireCodeTests
{
    [Theory]
    [InlineData(SafeSearch.Off, "off")]
    [InlineData(SafeSearch.Moderate, "active")]
    [InlineData(SafeSearch.Strict, "active")]
    public void SafeSearch_MapsToSafe(SafeSearch level, string expected) => Assert.Equal(expected, level.SerpApiCode);

    [Theory]
    [InlineData(TimeRange.Day, "qdr:d")]
    [InlineData(TimeRange.Week, "qdr:w")]
    [InlineData(TimeRange.Month, "qdr:m")]
    [InlineData(TimeRange.Year, "qdr:y")]
    public void TimeRange_MapsToTbs(TimeRange range, string expected) => Assert.Equal(expected, range.SerpApiCode);

    [Theory]
    [InlineData(SerpApiDevice.Desktop, "desktop")]
    [InlineData(SerpApiDevice.Tablet, "tablet")]
    [InlineData(SerpApiDevice.Mobile, "mobile")]
    public void Device_MapsToDevice(SerpApiDevice device, string expected) => Assert.Equal(expected, device.SerpApiCode);

    [Fact]
    public void UndefinedValues_Throw()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ((SafeSearch)99).SerpApiCode);
        Assert.Throws<ArgumentOutOfRangeException>(() => ((TimeRange)99).SerpApiCode);
        Assert.Throws<ArgumentOutOfRangeException>(() => ((SerpApiDevice)99).SerpApiCode);
    }
}
