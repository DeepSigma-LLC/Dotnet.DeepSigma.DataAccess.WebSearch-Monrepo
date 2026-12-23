using DeepSigma.DataAccess.WebSearch.Abstraction;
using Xunit;

namespace DeepSigma.DataAccess.WebSearch.Serper.Tests;

public class OptionsTests
{
    [Fact]
    public void Defaults()
    {
        var options = new SerperOptions();

        Assert.Null(options.ApiKey);
        Assert.Equal(new Uri("https://google.serper.dev/"), options.BaseUri);
        Assert.Equal(TimeSpan.FromSeconds(30), options.Timeout);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ApiKey_RejectsBlank(string key)
    {
        Assert.Throws<ArgumentException>(() => new SerperOptions { ApiKey = key });
    }

    [Fact]
    public void ApiKey_IsTrimmed()
    {
        Assert.Equal("abc", new SerperOptions { ApiKey = " abc " }.ApiKey);
    }

    [Fact]
    public void BaseUri_RejectsRelativeOrNull()
    {
        Assert.Throws<ArgumentException>(() => new SerperOptions { BaseUri = new Uri("/x", UriKind.Relative) });
        Assert.Throws<ArgumentException>(() => new SerperOptions { BaseUri = null! });
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(301)]
    public void Timeout_RejectsOutOfRange(int seconds)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SerperOptions { Timeout = TimeSpan.FromSeconds(seconds) });
    }
}

public class SearchOptionsTests
{
    [Fact]
    public void SerperSearchOptions_IsAWebSearchOptions_AndSurvivesWith()
    {
        WebSearchOptions options = new SerperSearchOptions { Location = "Paris", Page = 2 };

        var copy = options with { Page = 5 };

        var serper = Assert.IsType<SerperSearchOptions>(copy);
        Assert.Equal("Paris", serper.Location);
        Assert.Equal(5, serper.Page);
    }

    [Fact]
    public void AllowedPageSizes_AreAscending()
    {
        Assert.Equal([10, 20, 30, 40, 50, 100], SerperSearchOptions.AllowedPageSizes);
    }
}
