using System.Net;
using System.Text;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using Xunit;

namespace DeepSigma.DataAccess.WebSearch.Searxng.Tests;

public class SearxngClientTests
{
    private static readonly Uri BaseUri = new("http://test.local");

    private static SearxngOptions Options(string? userAgent = null) => new()
    {
        BaseUri = BaseUri,
        Timeout = TimeSpan.FromSeconds(10),
        UserAgent = userAgent,
    };

    private static (SearxngClient Client, FakeHttpMessageHandler Handler) Create(HttpResponseMessage response, SearxngOptions? options = null)
    {
        var handler = new FakeHttpMessageHandler(response);
        return (new SearxngClient(new HttpClient(handler), options ?? Options()), handler);
    }

    private static SearxngClient CreateThrowing(Exception exception) =>
        new(new HttpClient(new FakeHttpMessageHandler(exception)), Options());

    private static HttpResponseMessage Json(string json) =>
        new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    [Fact]
    public async Task SearchAsync_ValidResponse_ReturnsResults()
    {
        var (client, _) = Create(Json("""
            {
                "results": [
                    { "title": "Example", "url": "https://example.com", "content": "A snippet", "engine": "bing", "score": 1.5 }
                ],
                "number_of_results": 1
            }
            """));

        var response = await client.SearchAsync("test", cancellationToken: TestContext.Current.CancellationToken);

        var result = Assert.Single(response.Results);
        Assert.Equal("Example", result.Title);
        Assert.Equal("https://example.com", result.Url);
        Assert.Equal("A snippet", result.Snippet);
        Assert.Equal("bing", result.Engine);
        Assert.Equal(1.5, result.Score);
    }

    [Fact]
    public async Task SearchAsync_EmptyResults_ReturnsEmptyList()
    {
        var (client, _) = Create(Json("""{"results":[],"number_of_results":0}"""));

        var response = await client.SearchAsync("test", cancellationToken: TestContext.Current.CancellationToken);

        Assert.Empty(response.Results);
    }

    [Fact]
    public async Task SearchAsync_SendsQueryToSearchPathWithHeaders()
    {
        var (client, handler) = Create(Json("""{"results":[]}"""), Options(userAgent: "MyApp/1.0"));

        await client.SearchAsync("hello world", new WebSearchOptions { Page = 2 }, TestContext.Current.CancellationToken);

        var request = Assert.Single(handler.Requests);
        Assert.Equal("http://test.local/search?q=hello%20world&format=json&pageno=2", request.RequestUri!.AbsoluteUri);
        Assert.Contains("application/json", request.Headers.Accept.ToString());
        Assert.Contains("MyApp/1.0", request.Headers.UserAgent.ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SearchAsync_BlankQuery_ThrowsArgumentException(string? query)
    {
        var (client, _) = Create(Json("{}"));

        await Assert.ThrowsAnyAsync<ArgumentException>(() =>
            client.SearchAsync(query!, cancellationToken: TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden, typeof(ProviderConfigurationException))]
    [InlineData(HttpStatusCode.NotFound, typeof(ProviderConfigurationException))]
    [InlineData(HttpStatusCode.Unauthorized, typeof(AuthenticationFailedException))]
    [InlineData(HttpStatusCode.TooManyRequests, typeof(RateLimitedException))]
    [InlineData(HttpStatusCode.BadRequest, typeof(InvalidSearchRequestException))]
    [InlineData(HttpStatusCode.InternalServerError, typeof(ProviderUnavailableException))]
    [InlineData(HttpStatusCode.BadGateway, typeof(ProviderUnavailableException))]
    public async Task SearchAsync_HttpFailure_MapsToSharedErrorFamily(HttpStatusCode status, Type expected)
    {
        var (client, _) = Create(new HttpResponseMessage(status) { Content = new StringContent("") });

        var ex = await Assert.ThrowsAnyAsync<WebSearchException>(() =>
            client.SearchAsync("test", cancellationToken: TestContext.Current.CancellationToken));

        Assert.IsType(expected, ex);
        Assert.Equal("searxng", ex.Provider);
    }

    [Fact]
    public async Task SearchAsync_Forbidden_ExplainsJsonFormat()
    {
        var (client, _) = Create(new HttpResponseMessage(HttpStatusCode.Forbidden));

        var ex = await Assert.ThrowsAsync<ProviderConfigurationException>(() =>
            client.SearchAsync("test", cancellationToken: TestContext.Current.CancellationToken));

        Assert.Contains("search.formats", ex.Message);
    }

    [Fact]
    public async Task SearchAsync_RateLimited_CarriesRetryAfter()
    {
        var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests) { Content = new StringContent("") };
        response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(30));
        var (client, _) = Create(response);

        var ex = await Assert.ThrowsAsync<RateLimitedException>(() =>
            client.SearchAsync("test", cancellationToken: TestContext.Current.CancellationToken));

        Assert.Equal(TimeSpan.FromSeconds(30), ex.RetryAfter);
    }

    [Fact]
    public async Task SearchAsync_NetworkFailure_ThrowsProviderUnavailable()
    {
        var client = CreateThrowing(new HttpRequestException("connection refused"));

        var ex = await Assert.ThrowsAsync<ProviderUnavailableException>(() =>
            client.SearchAsync("test", cancellationToken: TestContext.Current.CancellationToken));

        Assert.IsType<HttpRequestException>(ex.InnerException);
    }

    [Fact]
    public async Task SearchAsync_MalformedJson_ThrowsProviderResponseException()
    {
        var (client, _) = Create(Json("this is not json"));

        await Assert.ThrowsAsync<ProviderResponseException>(() =>
            client.SearchAsync("test", cancellationToken: TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task SearchAsync_MetadataReflectsQueryAndPage()
    {
        var (client, _) = Create(Json("""{"results":[],"number_of_results":0}"""));

        var response = await client.SearchAsync("hello", new WebSearchOptions { Page = 2 }, TestContext.Current.CancellationToken);

        Assert.Equal(0, response.Metadata.ResultCount);
        Assert.Equal("hello", response.Metadata.Query);
        Assert.Equal(2, response.Metadata.Page);
        Assert.Equal(BaseUri.ToString(), response.Metadata.InstanceBaseUrl);
    }

    [Fact]
    public void Constructor_WithoutBaseUri_Throws()
    {
        Assert.Throws<ArgumentException>(() => new SearxngClient(new HttpClient(), new SearxngOptions()));
    }

    [Fact]
    public void Options_RejectInvalidValues()
    {
        var options = new SearxngOptions();

        Assert.Throws<ArgumentException>(() => options.BaseUri = new Uri("/relative", UriKind.Relative));
        Assert.Throws<ArgumentOutOfRangeException>(() => options.Timeout = TimeSpan.Zero);
        Assert.Throws<ArgumentOutOfRangeException>(() => options.Timeout = TimeSpan.FromHours(1));
        Assert.Throws<ArgumentException>(() => options.SearchPath = "search");
    }
}
