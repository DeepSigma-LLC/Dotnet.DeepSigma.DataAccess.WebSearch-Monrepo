using System.Net;
using System.Text;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DeepSigma.DataAccess.WebSearch.Searxng.Tests;

public class SearxngSearchProviderTests
{
    private static SearxngSearchProvider Create(string json) =>
        new(new SearxngClient(
            new HttpClient(new FakeHttpMessageHandler(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json"),
            })),
            new SearxngOptions { BaseUri = new Uri("http://test.local") }));

    [Fact]
    public async Task SearchAsync_MapsResultsToHitsInRankOrder()
    {
        var provider = Create("""
            {
              "results": [
                { "title": "First", "url": "https://a.example", "content": "A", "engine": "bing", "engines": ["bing", "duckduckgo"],
                  "score": 2.0, "category": "general", "pretty_url": "a.example", "publishedDate": "2024-12-23T00:00:00",
                  "author": "Ann", "thumbnail": "https://a.example/t.png", "img_src": "https://a.example/i.png",
                  "iframe_src": "https://a.example/embed", "template": "default.html" },
                { "title": "", "url": "https://b.example", "engine": "bing" }
              ]
            }
            """);

        var hits = await provider.SearchAsync("q", cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(2, hits.Count);
        var first = hits[0];
        Assert.Equal("https://a.example", first.Url);
        Assert.Equal("First", first.Title);
        Assert.Equal("A", first.Snippet);
        Assert.Equal("searxng", first.Provider);
        Assert.Equal(1, first.Rank);
        Assert.Equal(2.0, first.Score);
        Assert.Equal("bing", first.Engine);
        Assert.Equal(["bing", "duckduckgo"], first.Engines);
        Assert.Equal("general", first.Category);
        Assert.Equal("a.example", first.DisplayUrl);
        Assert.Equal(2024, first.PublishedAt?.Year);
        Assert.Equal("Ann", first.Author);
        Assert.Equal("https://a.example/t.png", first.ThumbnailUrl);
        Assert.Equal("https://a.example/i.png", first.ImageUrl);
        Assert.Equal("https://a.example/embed", first.EmbedUrl);
        Assert.Equal("default.html", first.AdditionalData["template"]);

        Assert.Equal(2, hits[1].Rank);
        Assert.Null(hits[1].Title);   // blank titles become null
    }

    [Fact]
    public void Name_IsSearxng()
    {
        Assert.Equal("searxng", Create("{}").Name);
    }

    [Fact]
    public void AddSearxng_RegistersKeyedAndDefaultProvider()
    {
        var services = new ServiceCollection();
        services.AddSearxng(o => o.BaseUri = new Uri("http://localhost:8080"));

        using var sp = services.BuildServiceProvider();

        Assert.IsType<SearxngSearchProvider>(sp.GetRequiredKeyedService<IWebSearchProvider>("searxng"));
        Assert.IsType<SearxngSearchProvider>(sp.GetRequiredService<IWebSearchProvider>());
        Assert.Equal(new Uri("http://localhost:8080"), sp.GetRequiredService<SearxngClient>().BaseUri);
    }
}
