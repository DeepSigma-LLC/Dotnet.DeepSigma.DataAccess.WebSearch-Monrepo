using Xunit;
using static DeepSigma.DataAccess.WebSearch.Serper.Tests.TestConfig;

namespace DeepSigma.DataAccess.WebSearch.Serper.Tests;

/// <summary>Parses the saved responses under <c>Data/</c> (see <c>Data/README.md</c> for where they come from).</summary>
public class FixtureParsingTests
{
    [Fact]
    public void Search_ParsesEveryTypedBlock()
    {
        var response = SearchData.GetSearchFromJson(ReadFixture("Search/search_apple.json"));

        Assert.NotNull(response);
        Assert.Equal("apple inc", response.SearchParameters!.Query);
        Assert.Equal("search", response.SearchParameters.Type);
        Assert.Equal("google", response.SearchParameters.Engine);
        Assert.True(response.Credits >= 1);

        Assert.NotEmpty(response.Organic);
        Assert.All(response.Organic, r =>
        {
            Assert.True(r.Position >= 1);
            Assert.False(string.IsNullOrEmpty(r.Title));
            Assert.StartsWith("http", r.Link);
        });
        Assert.NotEmpty(response.Organic[0].Sitelinks!);
        Assert.Contains(response.Organic, r => r.Attributes is { Count: > 0 });
        Assert.Contains(response.Organic, r => r.Date is not null);

        Assert.Equal("Apple", response.KnowledgeGraph!.Title);
        Assert.Equal("Wikipedia", response.KnowledgeGraph.DescriptionSource);
        Assert.True(response.KnowledgeGraph.Attributes!.ContainsKey("Headquarters"));
        Assert.False(string.IsNullOrEmpty(response.AnswerBox!.Snippet));
        Assert.NotEmpty(response.AnswerBox.SnippetHighlighted!);
        Assert.NotEmpty(response.TopStories);
        Assert.NotEmpty(response.PeopleAlsoAsk);
        Assert.All(response.PeopleAlsoAsk, q => Assert.EndsWith("?", q.Question));
        Assert.NotEmpty(response.RelatedSearches);
        Assert.All(response.RelatedSearches, r => Assert.False(string.IsNullOrEmpty(r.Query)));
    }

    [Fact]
    public void NoResults_ParsesAsEmpty()
    {
        var response = SearchData.GetSearchFromJson(ReadFixture("Search/search_no_results.json"));

        Assert.NotNull(response);
        Assert.Empty(response.Organic);
        Assert.Empty(response.PeopleAlsoAsk);
        Assert.Null(response.AnswerBox);
    }

    [Fact]
    public void News_Parses()
    {
        var response = NewsData.GetNewsSearchFromJson(ReadFixture("News/news_apple.json"));

        Assert.Equal("news", response!.SearchParameters!.Type);
        Assert.NotEmpty(response.News);
        Assert.All(response.News, n =>
        {
            Assert.StartsWith("http", n.Link);
            Assert.False(string.IsNullOrEmpty(n.Source));
            Assert.False(string.IsNullOrEmpty(n.Date));
        });
    }

    [Fact]
    public void Images_Parse()
    {
        var response = ImagesData.GetImageSearchFromJson(ReadFixture("Images/images_apple.json"));

        var image = Assert.Single(response!.Images);
        Assert.StartsWith("http", image.ImageUrl);
        Assert.True(image.ImageWidth > 0 && image.ImageHeight > 0);
        Assert.False(string.IsNullOrEmpty(image.Domain));
    }

    [Fact]
    public void Videos_Parse()
    {
        var response = VideosData.GetVideoSearchFromJson(ReadFixture("Videos/videos_apple.json"));

        Assert.NotEmpty(response!.Videos);
        Assert.All(response.Videos, v =>
        {
            Assert.StartsWith("http", v.Link);
            Assert.False(string.IsNullOrEmpty(v.Duration));
        });
    }

    [Fact]
    public void Places_Parse()
    {
        var response = PlacesData.GetPlaceSearchFromJson(ReadFixture("Places/places_coffee.json"));

        Assert.Equal("Austin, Texas, United States", response!.SearchParameters!.Location);
        Assert.NotEmpty(response.Places);
        Assert.All(response.Places, p =>
        {
            Assert.False(string.IsNullOrEmpty(p.Title));
            Assert.NotNull(p.Latitude);
            Assert.NotNull(p.Longitude);
            Assert.False(string.IsNullOrEmpty(p.Cid));
        });
    }

    [Fact]
    public void Shopping_Parses()
    {
        var response = ShoppingData.GetShoppingSearchFromJson(ReadFixture("Shopping/shopping_headphones.json"));

        Assert.NotEmpty(response!.Shopping);
        Assert.All(response.Shopping, s =>
        {
            Assert.False(string.IsNullOrEmpty(s.Price));
            Assert.False(string.IsNullOrEmpty(s.ProductId));
        });
        Assert.Equal("12", response.Shopping[1].Offers);
    }

    [Fact]
    public void Scholar_Parses()
    {
        var response = ScholarData.GetScholarSearchFromJson(ReadFixture("Scholar/scholar_transformers.json"));

        var paper = Assert.Single(response!.Organic);
        Assert.Equal(2017, paper.Year);
        Assert.True(paper.CitedBy > 0);
        Assert.False(string.IsNullOrEmpty(paper.PublicationInfo));
    }

    [Fact]
    public void Autocomplete_Parses()
    {
        var response = AutocompleteData.GetAutocompleteFromJson(ReadFixture("Autocomplete/autocomplete_apple.json"));

        Assert.NotEmpty(response!.Suggestions);
        Assert.All(response.Suggestions, s => Assert.StartsWith("apple", s.Value));
    }

    [Fact]
    public void UnmodeledBlocks_LandInAdditionalData()
    {
        var response = SearchData.GetSearchFromJson("""{"searchParameters":{"q":"x"},"organic":[],"images":[{"title":"t"}],"credits":"1"}""");

        Assert.True(response!.AdditionalData!.ContainsKey("images"));
        Assert.Equal(1, response.Credits);
    }
}
