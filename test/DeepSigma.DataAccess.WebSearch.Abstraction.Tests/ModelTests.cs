using System.Net;

namespace DeepSigma.DataAccess.WebSearch.Abstraction.Tests;

public class SearchHitTests
{
    [Fact]
    public void Constructor_SetsRequiredValues_AndSensibleDefaults()
    {
        var before = DateTimeOffset.UtcNow;
        var hit = new SearchHit("https://example.com", "Title", "Snippet", "searxng");

        Assert.Equal("https://example.com", hit.Url);
        Assert.Equal("Title", hit.Title);
        Assert.Equal("Snippet", hit.Snippet);
        Assert.Equal("searxng", hit.Provider);
        Assert.Null(hit.Rank);
        Assert.Null(hit.Score);
        Assert.Empty(hit.Engines);
        Assert.Empty(hit.AdditionalData);
        Assert.InRange(hit.RetrievedAt, before, DateTimeOffset.UtcNow);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_RejectsBlankUrl(string url)
    {
        Assert.Throws<ArgumentException>(() => new SearchHit(url, null, null, "searxng"));
    }

    [Fact]
    public void Constructor_RejectsBlankProvider()
    {
        Assert.Throws<ArgumentException>(() => new SearchHit("https://example.com", null, null, " "));
    }

    [Fact]
    public void With_StillValidates()
    {
        var hit = new SearchHit("https://example.com", null, null, "searxng");

        Assert.Throws<ArgumentException>(() => hit with { Url = "" });
    }

    [Fact]
    public void Records_WithSameValues_AreEqual()
    {
        var at = DateTimeOffset.UtcNow;
        var a = new SearchHit("https://example.com", "T", null, "brave") { Rank = 1, RetrievedAt = at };
        var b = new SearchHit("https://example.com", "T", null, "brave") { Rank = 1, RetrievedAt = at };

        Assert.Equal(a, b);
        Assert.NotEqual(a, b with { Rank = 2 });
    }
}

public class FetchedPageTests
{
    [Fact]
    public void EffectiveUrl_IsFinalUrl_WhenRedirected()
    {
        var page = new FetchedPage(new Uri("https://a.example/old"), "<html/>", HttpStatusCode.OK, DateTimeOffset.UtcNow)
        {
            FinalUrl = new Uri("https://a.example/new"),
        };

        Assert.Equal(new Uri("https://a.example/new"), page.EffectiveUrl);
    }

    [Fact]
    public void EffectiveUrl_IsRequestedUrl_WithoutRedirect()
    {
        var page = new FetchedPage(new Uri("https://a.example/"), "<html/>", HttpStatusCode.OK, DateTimeOffset.UtcNow);

        Assert.Null(page.FinalUrl);
        Assert.Equal(new Uri("https://a.example/"), page.EffectiveUrl);
    }
}

public class ExtractedContentTests
{
    private static readonly FetchedPage Page =
        new(new Uri("https://a.example/"), "<html/>", HttpStatusCode.OK, DateTimeOffset.UtcNow) { FinalUrl = new Uri("https://b.example/") };

    [Fact]
    public void Url_ComesFromThePagesEffectiveUrl()
    {
        Assert.Equal(new Uri("https://b.example/"), new ExtractedContent(Page, "text").Url);
    }

    [Fact]
    public void HasText_ReflectsMainText()
    {
        Assert.True(new ExtractedContent(Page, "text").HasText);
        Assert.False(new ExtractedContent(Page, "").HasText);
    }

    [Fact]
    public void OptionalValues_DefaultToNullOrEmpty()
    {
        var content = new ExtractedContent(Page, "text");

        Assert.Null(content.Title);
        Assert.Null(content.Excerpt);
        Assert.Null(content.Byline);
        Assert.Null(content.Language);
        Assert.Null(content.PublishedAt);
        Assert.Empty(content.AdditionalData);
    }
}

public class WebSearchOptionsTests
{
    [Fact]
    public void Defaults_AreFirstPageAndProviderDefaults()
    {
        var options = new WebSearchOptions();

        Assert.Equal(1, options.Page);
        Assert.Null(options.ResultsPerPage);
        Assert.Null(options.Language);
        Assert.Null(options.Country);
        Assert.Null(options.SafeSearch);
        Assert.Null(options.TimeRange);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Page_BelowOne_Throws(int page)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new WebSearchOptions { Page = page });
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void ResultsPerPage_OutOfRange_Throws(int count)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new WebSearchOptions { ResultsPerPage = count });
    }

    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    public void ResultsPerPage_InRange_IsAccepted(int count)
    {
        Assert.Equal(count, new WebSearchOptions { ResultsPerPage = count }.ResultsPerPage);
    }

    private sealed record ProviderOptions : WebSearchOptions
    {
        public string? Extra { get; init; }
    }

    [Fact]
    public void DerivedOptions_KeepTheirTypeThroughWith()
    {
        WebSearchOptions options = new ProviderOptions { Extra = "x", Language = "en" };

        var next = options with { Page = 2 };

        var derived = Assert.IsType<ProviderOptions>(next);
        Assert.Equal("x", derived.Extra);
        Assert.Equal("en", derived.Language);
        Assert.Equal(2, derived.Page);
    }
}
