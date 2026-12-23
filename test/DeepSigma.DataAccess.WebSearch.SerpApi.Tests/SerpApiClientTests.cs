using System.Net;
using System.Net.Http.Headers;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using Xunit;
using static DeepSigma.DataAccess.WebSearch.SerpApi.Tests.TestConfig;

namespace DeepSigma.DataAccess.WebSearch.SerpApi.Tests;

public class SerpApiClientTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetGoogleSearch_SendsKeyAndParameters()
    {
        var (client, handler) = Create(Json(ReadFixture("Search/google_coffee.json")));

        var response = await client.Search.GetGoogleSearch("Coffee",
            new SerpApiSearchOptions { Engine = "bing", Page = 2, Language = "en" }, Ct);

        Assert.NotNull(response);
        var request = Assert.Single(handler.Requests);
        Assert.Equal("https://serpapi.test/search.json?engine=google&q=Coffee&start=10&hl=en&api_key=test-key-123",
            request.RequestUri!.AbsoluteUri);
        Assert.Equal(HttpMethod.Get, request.Method);
    }

    [Fact]
    public async Task GetSearch_UsesEngineFromOptions()
    {
        var (client, handler) = Create(Json(ReadFixture("Search/bing_coffee.json")));

        var response = await client.Search.GetSearch("Coffee", new SerpApiSearchOptions { Engine = "bing" }, Ct);

        Assert.Equal(2, response!.OrganicResults.Count);
        Assert.Contains("engine=bing", handler.Requests[0].RequestUri!.Query);
    }

    [Fact]
    public async Task GetSearchJson_ReturnsRawBody()
    {
        var (client, handler) = Create(Json("""{"video_results":[]}"""));

        var json = await client.Search.GetSearchJson("youtube", new Dictionary<string, string> { ["search_query"] = "cats" }, Ct);

        Assert.Equal("""{"video_results":[]}""", json);
        Assert.Equal("?engine=youtube&search_query=cats&api_key=test-key-123", handler.Requests[0].RequestUri!.Query);
    }

    [Fact]
    public async Task GetAccount_CallsAccountEndpoint()
    {
        var (client, handler) = Create(Json(ReadFixture("Account/account.json")));

        var account = await client.Account.GetAccount(Ct);

        Assert.Equal("Big Data Plan", account!.PlanName);
        Assert.Equal("https://serpapi.test/account.json?api_key=test-key-123", handler.Requests[0].RequestUri!.AbsoluteUri);
    }

    [Fact]
    public async Task GetLocations_SendsNoKey()
    {
        var (client, handler) = Create(Json(ReadFixture("Locations/locations_austin.json")));

        var locations = await client.Locations.GetLocations("Austin", 3, Ct);

        Assert.Equal(3, locations!.Count);
        Assert.Equal("https://serpapi.test/locations.json?q=Austin&limit=3", handler.Requests[0].RequestUri!.AbsoluteUri);
    }

    [Fact]
    public async Task GetLocations_RejectsZeroLimit()
    {
        var (client, _) = Create(Json("[]"));

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Locations.GetLocations("x", 0, Ct));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Search_BlankQuery_Throws(string? query)
    {
        var (client, _) = Create(Json("{}"));

        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Search.GetGoogleSearch(query!, cancellationToken: Ct));
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, """{"error":"Invalid API key. Your API key should be here: https://serpapi.com/manage-api-key"}""", typeof(AuthenticationFailedException))]
    [InlineData(HttpStatusCode.Forbidden, """{"error":"This account is deleted."}""", typeof(AuthenticationFailedException))]
    [InlineData(HttpStatusCode.TooManyRequests, """{"error":"Your account has run out of searches."}""", typeof(QuotaExceededException))]
    [InlineData(HttpStatusCode.TooManyRequests, """{"error":"Your hourly throughput limit has been reached."}""", typeof(RateLimitedException))]
    [InlineData(HttpStatusCode.BadRequest, """{"error":"Missing query `q` parameter."}""", typeof(InvalidSearchRequestException))]
    [InlineData(HttpStatusCode.Gone, """{"error":"Search expired."}""", typeof(InvalidSearchRequestException))]
    [InlineData(HttpStatusCode.InternalServerError, "", typeof(ProviderUnavailableException))]
    [InlineData(HttpStatusCode.ServiceUnavailable, """{"error":"We couldn't get valid results for this search. Please try again later."}""", typeof(ProviderUnavailableException))]
    [InlineData(HttpStatusCode.BadGateway, "<html>bad gateway</html>", typeof(ProviderUnavailableException))]
    [InlineData(HttpStatusCode.OK, """{"error":"Invalid API key."}""", typeof(AuthenticationFailedException))]
    [InlineData(HttpStatusCode.OK, """{"error":"Your account has run out of searches."}""", typeof(QuotaExceededException))]
    public async Task Search_Failure_MapsToSharedErrorFamily(HttpStatusCode status, string body, Type expected)
    {
        var (client, _) = Create(Json(body, status));

        var ex = await Assert.ThrowsAnyAsync<WebSearchException>(() => client.Search.GetGoogleSearch("q", cancellationToken: Ct));

        Assert.IsType(expected, ex);
        Assert.Equal("serpapi", ex.Provider);
        Assert.DoesNotContain(TestKey, ex.Message);
    }

    [Fact]
    public async Task Search_RateLimited_CarriesRetryAfter()
    {
        var response = Json("""{"error":"Too many requests."}""", HttpStatusCode.TooManyRequests);
        response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(30));
        var (client, _) = Create(response);

        var ex = await Assert.ThrowsAsync<RateLimitedException>(() => client.Search.GetGoogleSearch("q", cancellationToken: Ct));

        Assert.Equal(TimeSpan.FromSeconds(30), ex.RetryAfter);
    }

    [Fact]
    public async Task Search_NoResults_ReturnsEmptyResponse()
    {
        var (client, _) = Create(Json(ReadFixture("Search/google_no_results.json")));

        var response = await client.Search.GetGoogleSearch("nothing", cancellationToken: Ct);

        Assert.NotNull(response);
        Assert.Empty(response.OrganicResults);
        Assert.Equal("Fully empty", response.SearchInformation!.OrganicResultsState);
        Assert.Contains("hasn't returned any results", response.Error);
    }

    [Fact]
    public async Task Search_NetworkFailure_ThrowsProviderUnavailable()
    {
        var client = CreateThrowing(new HttpRequestException("connection refused"));

        var ex = await Assert.ThrowsAsync<ProviderUnavailableException>(() => client.Search.GetGoogleSearch("q", cancellationToken: Ct));

        Assert.IsType<HttpRequestException>(ex.InnerException);
    }

    [Fact]
    public async Task Search_Timeout_ThrowsProviderUnavailable()
    {
        var client = CreateThrowing(new TaskCanceledException("timed out", new TimeoutException()));

        await Assert.ThrowsAsync<ProviderUnavailableException>(() => client.Search.GetGoogleSearch("q", cancellationToken: Ct));
    }

    [Fact]
    public async Task Search_CallerCancellation_IsNotWrapped()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var client = CreateThrowing(new TaskCanceledException());

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.Search.GetGoogleSearch("q", cancellationToken: cts.Token));
    }

    [Theory]
    [InlineData("this is not json")]
    [InlineData("""{"organic_results":"oops"}""")]
    [InlineData("")]
    public async Task Search_BadJson_ThrowsProviderResponseException(string body)
    {
        var (client, _) = Create(Json(body));

        await Assert.ThrowsAsync<ProviderResponseException>(() => client.Search.GetGoogleSearch("q", cancellationToken: Ct));
    }

    [Fact]
    public async Task JsonLogger_ReceivesBodies_EvenOnFailure()
    {
        List<string> captured = [];
        var (client, _) = Create(Json("""{"error":"Invalid API key."}""", HttpStatusCode.Unauthorized), Options(captured.Add));

        await Assert.ThrowsAsync<AuthenticationFailedException>(() => client.Account.GetAccount(Ct));

        Assert.Equal("""{"error":"Invalid API key."}""", Assert.Single(captured));
    }

    [Fact]
    public void Constructor_RequiresApiKey()
    {
        Assert.ThrowsAny<ArgumentException>(() => new SerpApiAPI(" "));
        Assert.Throws<ArgumentException>(() => new SerpApiAPI(new HttpClient(), new SerpApiOptions()));
    }

    [Fact]
    public void Constructor_WithKey_DoesNotModifyGivenOptions()
    {
        var options = new SerpApiOptions { Timeout = TimeSpan.FromSeconds(5) };

        _ = new SerpApiAPI("key", options);

        Assert.Null(options.ApiKey);
    }
}
