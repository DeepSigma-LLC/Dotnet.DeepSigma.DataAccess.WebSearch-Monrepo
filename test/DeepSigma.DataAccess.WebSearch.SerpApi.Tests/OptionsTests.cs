using Xunit;

namespace DeepSigma.DataAccess.WebSearch.SerpApi.Tests;

public class OptionsTests
{
    [Fact]
    public void Defaults()
    {
        var options = new SerpApiOptions();

        Assert.Null(options.ApiKey);
        Assert.Equal(new Uri("https://serpapi.com/"), options.BaseUri);
        Assert.Equal(TimeSpan.FromSeconds(60), options.Timeout);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ApiKey_RejectsBlank(string key)
    {
        Assert.Throws<ArgumentException>(() => new SerpApiOptions { ApiKey = key });
    }

    [Fact]
    public void ApiKey_IsTrimmed()
    {
        Assert.Equal("abc", new SerpApiOptions { ApiKey = " abc " }.ApiKey);
    }

    [Fact]
    public void BaseUri_RejectsRelativeOrNull()
    {
        Assert.Throws<ArgumentException>(() => new SerpApiOptions { BaseUri = new Uri("/x", UriKind.Relative) });
        Assert.Throws<ArgumentException>(() => new SerpApiOptions { BaseUri = null! });
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(301)]
    public void Timeout_RejectsOutOfRange(int seconds)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SerpApiOptions { Timeout = TimeSpan.FromSeconds(seconds) });
    }
}
