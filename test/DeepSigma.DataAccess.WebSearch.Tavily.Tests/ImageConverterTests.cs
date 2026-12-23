using System.Text.Json;
using Xunit;

namespace DeepSigma.DataAccess.WebSearch.Tavily.Tests;

public class ImageConverterTests
{
    [Fact]
    public void Images_AcceptStringsObjectsAndNulls()
    {
        var response = SearchData.GetSearchFromJson("""
            {"images":["https://a.test/1.png",{"url":"https://a.test/2.png","description":"two","extra":{"x":1}},null],
             "results":[{"url":"https://r.test","images":null}]}
            """);

        Assert.NotNull(response);
        Assert.Equal(2, response.Images.Count);
        Assert.Equal("https://a.test/1.png", response.Images[0].Url);
        Assert.Null(response.Images[0].Description);
        Assert.Equal("https://a.test/2.png", response.Images[1].Url);
        Assert.Equal("two", response.Images[1].Description);
        Assert.Empty(response.Results[0].Images);
    }

    [Fact]
    public void MissingImages_ParseAsEmpty()
    {
        var response = SearchData.GetSearchFromJson("""{"results":[{"url":"https://r.test"}]}""");

        Assert.Empty(response!.Images);
        Assert.Empty(response.Results[0].Images);
    }

    [Theory]
    [InlineData("""{"images":"oops"}""")]
    [InlineData("""{"images":[42]}""")]
    public void InvalidImages_Throw(string json) =>
        Assert.ThrowsAny<JsonException>(() => SearchData.GetSearchFromJson(json));
}
