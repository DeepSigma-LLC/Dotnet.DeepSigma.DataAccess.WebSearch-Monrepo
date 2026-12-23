using Xunit;

namespace DeepSigma.DataAccess.WebSearch.Brave.Tests;

public class OptionsTests
{
    [Fact]
    public void Defaults()
    {
        var options = new BraveOptions();

        Assert.Null(options.ApiKey);
        Assert.Equal(BraveOptions.DefaultBaseUri, options.BaseUri);
        Assert.Equal(TimeSpan.FromSeconds(15), options.Timeout);
        Assert.Equal(50, options.RequestsPerSecond);
        Assert.Equal(TimeSpan.FromMilliseconds(20), options.MinInterval);
        Assert.Null(options.ApiVersion);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ApiKey_RejectsBlank(string key) =>
        Assert.Throws<ArgumentException>(() => new BraveOptions { ApiKey = key });

    [Fact]
    public void ApiKey_AcceptsNullAndTrims()
    {
        Assert.Null(new BraveOptions { ApiKey = null }.ApiKey);
        Assert.Equal("abc", new BraveOptions { ApiKey = " abc " }.ApiKey);
    }

    [Fact]
    public void BaseUri_MustBeAbsolute_AndGetsTrailingSlash()
    {
        Assert.Throws<ArgumentException>(() => new BraveOptions { BaseUri = new Uri("/relative", UriKind.Relative) });
        Assert.Equal("http://proxy.local/brave/", new BraveOptions { BaseUri = new Uri("http://proxy.local/brave") }.BaseUri.AbsoluteUri);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(301)]
    public void Timeout_RejectsOutOfRange(int seconds) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new BraveOptions { Timeout = TimeSpan.FromSeconds(seconds) });

    [Theory]
    [InlineData(0)]
    [InlineData(1001)]
    public void RequestsPerSecond_RejectsOutOfRange(int value) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new BraveOptions { RequestsPerSecond = value });

    [Fact]
    public void RequestsPerSecond_SetsMinInterval() =>
        Assert.Equal(TimeSpan.FromSeconds(1), new BraveOptions { RequestsPerSecond = 1 }.MinInterval);

    [Theory]
    [InlineData("2023-10-11", true)]
    [InlineData("latest", false)]
    [InlineData("2023/10/11", false)]
    public void ApiVersion_MustBeADate(string version, bool valid)
    {
        if (valid)
            Assert.Equal(version, new BraveOptions { ApiVersion = version }.ApiVersion);
        else
            Assert.Throws<ArgumentException>(() => new BraveOptions { ApiVersion = version });
    }

    [Fact]
    public void Parameters_ValidateRanges()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new BraveWebSearchParameters { Count = 21 });
        Assert.Throws<ArgumentOutOfRangeException>(() => new BraveWebSearchParameters { Count = 0 });
        Assert.Throws<ArgumentOutOfRangeException>(() => new BraveWebSearchParameters { Offset = 10 });
        Assert.Throws<ArgumentOutOfRangeException>(() => new BraveNewsSearchParameters { Count = 51 });
        Assert.Throws<ArgumentOutOfRangeException>(() => new BraveVideoSearchParameters { Offset = -1 });
        Assert.Throws<ArgumentOutOfRangeException>(() => new BraveImageSearchParameters { Count = 201 });
        Assert.Throws<ArgumentOutOfRangeException>(() => new BraveSuggestParameters { Count = 21 });

        Assert.Equal(20, new BraveWebSearchParameters { Count = 20 }.Count);
        Assert.Equal(200, new BraveImageSearchParameters { Count = 200 }.Count);
        Assert.Null(new BraveWebSearchParameters { Count = null }.Count);
    }
}
