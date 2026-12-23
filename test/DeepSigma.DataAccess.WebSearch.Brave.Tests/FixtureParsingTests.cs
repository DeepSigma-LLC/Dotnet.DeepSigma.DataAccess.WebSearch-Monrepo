using Xunit;

namespace DeepSigma.DataAccess.WebSearch.Brave.Tests;

/// <summary>
/// Parses the saved responses under <c>Data/</c>. See README.md in this folder: the fixtures were built from the
/// response shapes in Brave's API documentation (no API key was available to capture real responses), so the
/// assertions check structure and stable facts only.
/// </summary>
public class FixtureParsingTests
{
    [Fact]
    public void WebSearch_ParsesAllSections()
    {
        var response = WebData.GetWebSearchFromJson(TestConfig.Fixture("Web/web_search.json"));

        Assert.NotNull(response);
        Assert.Equal("search", response.Type);
        Assert.Equal("brave search", response.Query?.Original);
        Assert.True(response.Query?.MoreResultsAvailable);
        Assert.Equal("en", response.Query?.Language?.Main);

        var web = Assert.IsType<BraveWebResults>(response.Web);
        Assert.NotEmpty(web.Results);
        Assert.All(web.Results, r =>
        {
            Assert.False(string.IsNullOrWhiteSpace(r.Url));
            Assert.False(string.IsNullOrWhiteSpace(r.Title));
            Assert.NotNull(r.MetaUrl?.Hostname);
        });

        var first = web.Results[0];
        Assert.Equal("Brave", first.Profile?.Name);
        Assert.NotNull(first.Thumbnail?.Src);
        Assert.NotNull(first.ExtraSnippets);
        Assert.NotEmpty(first.ExtraSnippets);

        Assert.NotEmpty(response.News!.Results);
        var video = Assert.Single(response.Videos!.Results);
        Assert.Equal(1234, video.Video?.Views); // "1,234" as a string
        Assert.NotNull(response.Mixed);
    }

    [Fact]
    public void NewsSearch_ParsesResults()
    {
        var response = NewsData.GetNewsSearchFromJson(TestConfig.Fixture("News/news_search.json"));

        Assert.NotNull(response);
        Assert.Equal("news", response.Type);
        Assert.NotEmpty(response.Results);
        Assert.All(response.Results, r =>
        {
            Assert.False(string.IsNullOrWhiteSpace(r.Url));
            Assert.False(string.IsNullOrWhiteSpace(r.Title));
            Assert.NotNull(r.Age);
        });
        Assert.Contains(response.Results, r => r.Breaking == true);
    }

    [Fact]
    public void VideoSearch_ParsesViewsAsNumberOrString()
    {
        var response = VideosData.GetVideoSearchFromJson(TestConfig.Fixture("Videos/video_search.json"));

        Assert.NotNull(response);
        Assert.Equal("videos", response.Type);
        Assert.False(response.Extra?.MightBeOffensive);
        Assert.Equal(2, response.Results.Count);
        Assert.Equal(1_523_000, response.Results[0].Video?.Views);
        Assert.Equal(87_410, response.Results[1].Video?.Views);
        Assert.Equal("YouTube", response.Results[0].Video?.Publisher);
        Assert.Contains("bread", response.Results[0].Video!.Tags!);
    }

    [Fact]
    public void ImageSearch_ParsesProperties()
    {
        var response = ImagesData.GetImageSearchFromJson(TestConfig.Fixture("Images/image_search.json"));

        Assert.NotNull(response);
        Assert.Equal("images", response.Type);
        Assert.NotEmpty(response.Results);
        Assert.All(response.Results, r =>
        {
            Assert.NotNull(r.Properties?.Url);
            Assert.NotNull(r.Thumbnail?.Src);
            Assert.Contains(r.Confidence, new[] { "low", "medium", "high" });
        });
        Assert.Equal(4000, response.Results[0].Properties?.Width);
    }

    [Fact]
    public void Suggest_ParsesPlainAndRichSuggestions()
    {
        var response = SuggestData.GetSuggestionsFromJson(TestConfig.Fixture("Suggest/suggest.json"));

        Assert.NotNull(response);
        Assert.Equal("hello", response.Query?.Original);
        Assert.NotEmpty(response.Results);
        Assert.All(response.Results, r => Assert.False(string.IsNullOrWhiteSpace(r.Query)));
        var entity = Assert.Single(response.Results, r => r.Type == "entity");
        Assert.Equal("Hello Kitty", entity.Title);
    }

    [Fact]
    public void Spellcheck_ParsesCorrection()
    {
        var response = SpellcheckData.GetSpellcheckFromJson(TestConfig.Fixture("Spellcheck/spellcheck.json"));

        Assert.NotNull(response);
        Assert.Equal("helo wrld", response.Query?.Original);
        Assert.Equal("hello world", Assert.Single(response.Results).Query);
    }
}
