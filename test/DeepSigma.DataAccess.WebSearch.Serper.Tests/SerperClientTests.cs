using System.Net;
using System.Net.Http.Headers;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using Xunit;
using static DeepSigma.DataAccess.WebSearch.Serper.Tests.TestConfig;

namespace DeepSigma.DataAccess.WebSearch.Serper.Tests;

public class SerperClientTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetSearch_PostsJsonBodyWithKeyHeader()
    {
        var (client, handler) = Create(Json(ReadFixture("Search/search_apple.json")));

        var response = await client.Search.GetSearch("apple inc",
            new SerperSearchOptions { Page = 2, ResultsPerPage = 20, Language = "EN", Country = "us", TimeRange = TimeRange.Week, Autocorrect = false }, Ct);

        Assert.NotNull(response);
        var (request, body) = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("https://serper.test/search", request.RequestUri!.AbsoluteUri);
        Assert.Equal(TestKey, Assert.Single(request.Headers.GetValues("X-API-KEY")));
        Assert.Equal("application/json", request.Content!.Headers.ContentType!.MediaType);
        Assert.Equal("""{"q":"apple inc","gl":"us","hl":"en","num":20,"page":2,"tbs":"qdr:w","autocorrect":false}""", body);
        Assert.DoesNotContain(TestKey, request.RequestUri.AbsoluteUri);
    }

    [Theory]
    [InlineData("news")]
    [InlineData("images")]
    [InlineData("videos")]
    [InlineData("places")]
    [InlineData("shopping")]
    [InlineData("scholar")]
    [InlineData("autocomplete")]
    public async Task EveryGroup_PostsToItsEndpoint(string endpoint)
    {
        var (client, handler) = Create(Json("""{"searchParameters":{"q":"x"},"credits":1}"""));

        object? response = endpoint switch
        {
            "news" => await client.News.GetNewsSearch("x", cancellationToken: Ct),
            "images" => await client.Images.GetImageSearch("x", cancellationToken: Ct),
            "videos" => await client.Videos.GetVideoSearch("x", cancellationToken: Ct),
            "places" => await client.Places.GetPlaceSearch("x", cancellationToken: Ct),
            "shopping" => await client.Shopping.GetShoppingSearch("x", cancellationToken: Ct),
            "scholar" => await client.Scholar.GetScholarSearch("x", cancellationToken: Ct),
            "autocomplete" => await client.Autocomplete.GetAutocomplete("x", cancellationToken: Ct),
            _ => throw new ArgumentOutOfRangeException(nameof(endpoint)),
        };

        Assert.NotNull(response);
        Assert.Equal($"https://serper.test/{endpoint}", handler.Requests[0].Request.RequestUri!.AbsoluteUri);
        Assert.Equal("""{"q":"x"}""", handler.Requests[0].Body);
    }

    [Fact]
    public async Task Autocomplete_SendsOnlyLocaleFields()
    {
        var (client, handler) = Create(Json(ReadFixture("Autocomplete/autocomplete_apple.json")));

        var response = await client.Autocomplete.GetAutocomplete("apple",
            new SerperSearchOptions { Page = 3, ResultsPerPage = 50, Country = "gb", Language = "en", Location = "London", TimeRange = TimeRange.Day }, Ct);

        Assert.Equal(4, response!.Suggestions.Count);
        Assert.Equal("""{"q":"apple","gl":"gb","hl":"en","location":"London"}""", handler.Requests[0].Body);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task BlankQuery_Throws(string? query)
    {
        var (client, handler) = Create(Json("{}"));

        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Search.GetSearch(query!, cancellationToken: Ct));
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden, """{"message":"Unauthorized.","statusCode":403}""", typeof(AuthenticationFailedException))]
    [InlineData(HttpStatusCode.Forbidden, """{"message":"Unauthorized. Sign up for a free account.","statusCode":403}""", typeof(AuthenticationFailedException))]
    [InlineData(HttpStatusCode.Unauthorized, "", typeof(AuthenticationFailedException))]
    [InlineData(HttpStatusCode.BadRequest, """{"message":"Not enough credits","statusCode":400}""", typeof(QuotaExceededException))]
    [InlineData(HttpStatusCode.PaymentRequired, "", typeof(QuotaExceededException))]
    [InlineData(HttpStatusCode.TooManyRequests, """{"message":"Too many requests","statusCode":429}""", typeof(RateLimitedException))]
    [InlineData(HttpStatusCode.BadRequest, """{"message":"Query not allowed","statusCode":400}""", typeof(InvalidSearchRequestException))]
    [InlineData(HttpStatusCode.BadRequest, "<!DOCTYPE html><html><body><pre>Bad Request</pre></body></html>", typeof(InvalidSearchRequestException))]
    [InlineData(HttpStatusCode.InternalServerError, "", typeof(ProviderUnavailableException))]
    [InlineData(HttpStatusCode.BadGateway, "<html>bad gateway</html>", typeof(ProviderUnavailableException))]
    [InlineData(HttpStatusCode.ServiceUnavailable, """{"message":"Service unavailable","statusCode":503}""", typeof(ProviderUnavailableException))]
    [InlineData(HttpStatusCode.OK, """{"message":"Unauthorized.","statusCode":403}""", typeof(AuthenticationFailedException))]
    [InlineData(HttpStatusCode.OK, """{"message":"Not enough credits"}""", typeof(QuotaExceededException))]
    public async Task Failure_MapsToSharedErrorFamily(HttpStatusCode status, string body, Type expected)
    {
        var (client, _) = Create(Json(body, status));

        var ex = await Assert.ThrowsAnyAsync<WebSearchException>(() => client.Search.GetSearch("q", cancellationToken: Ct));

        Assert.IsType(expected, ex);
        Assert.Equal("serper", ex.Provider);
        Assert.DoesNotContain(TestKey, ex.Message);
    }

    [Fact]
    public async Task RateLimited_CarriesRetryAfter()
    {
        var response = Json("""{"message":"Too many requests","statusCode":429}""", HttpStatusCode.TooManyRequests);
        response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(30));
        var (client, _) = Create(response);

        var ex = await Assert.ThrowsAsync<RateLimitedException>(() => client.Search.GetSearch("q", cancellationToken: Ct));

        Assert.Equal(TimeSpan.FromSeconds(30), ex.RetryAfter);
    }

    [Fact]
    public async Task NoResults_ReturnsEmptyResponse()
    {
        var (client, _) = Create(Json(ReadFixture("Search/search_no_results.json")));

        var response = await client.Search.GetSearch("nothing", cancellationToken: Ct);

        Assert.NotNull(response);
        Assert.Empty(response.Organic);
        Assert.Null(response.KnowledgeGraph);
    }

    [Fact]
    public async Task NetworkFailure_ThrowsProviderUnavailable()
    {
        var client = CreateThrowing(new HttpRequestException("connection refused"));

        var ex = await Assert.ThrowsAsync<ProviderUnavailableException>(() => client.Search.GetSearch("q", cancellationToken: Ct));

        Assert.IsType<HttpRequestException>(ex.InnerException);
    }

    [Fact]
    public async Task Timeout_ThrowsProviderUnavailable()
    {
        var client = CreateThrowing(new TaskCanceledException("timed out", new TimeoutException()));

        await Assert.ThrowsAsync<ProviderUnavailableException>(() => client.Search.GetSearch("q", cancellationToken: Ct));
    }

    [Fact]
    public async Task CallerCancellation_IsNotWrapped()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var client = CreateThrowing(new TaskCanceledException());

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.Search.GetSearch("q", cancellationToken: cts.Token));
    }

    [Theory]
    [InlineData("this is not json")]
    [InlineData("""{"organic":"oops"}""")]
    [InlineData("")]
    public async Task BadJson_ThrowsProviderResponseException(string body)
    {
        var (client, _) = Create(Json(body));

        await Assert.ThrowsAsync<ProviderResponseException>(() => client.Search.GetSearch("q", cancellationToken: Ct));
    }

    [Fact]
    public async Task JsonLogger_ReceivesBodies_EvenOnFailure()
    {
        List<string> captured = [];
        var (client, _) = Create(Json("""{"message":"Unauthorized.","statusCode":403}""", HttpStatusCode.Forbidden), Options(captured.Add));

        await Assert.ThrowsAsync<AuthenticationFailedException>(() => client.News.GetNewsSearch("q", cancellationToken: Ct));

        Assert.Equal("""{"message":"Unauthorized.","statusCode":403}""", Assert.Single(captured));
    }

    [Fact]
    public void Constructor_RequiresApiKey()
    {
        Assert.ThrowsAny<ArgumentException>(() => new SerperAPI(" "));
        Assert.Throws<ArgumentException>(() => new SerperAPI(new HttpClient(), new SerperOptions()));
    }

    [Fact]
    public void Constructor_WithKey_DoesNotModifyGivenOptions()
    {
        var options = new SerperOptions { Timeout = TimeSpan.FromSeconds(5) };

        _ = new SerperAPI("key", options);

        Assert.Null(options.ApiKey);
    }
}
