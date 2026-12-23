using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Tavily.Internal;
using Xunit;
using static DeepSigma.DataAccess.WebSearch.Tavily.Tests.TestConfig;

namespace DeepSigma.DataAccess.WebSearch.Tavily.Tests;

public class TavilyClientTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetSearch_PostsJsonWithBearerKey()
    {
        var (client, handler) = Create(Json(ReadFixture("Search/search_messi.json")));

        var response = await client.Search.GetSearch("Who is Leo Messi?", Ct);

        Assert.NotNull(response);
        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("https://tavily.test/search", request.RequestUri!.AbsoluteUri);
        Assert.Equal("Bearer", request.Headers.Authorization!.Scheme);
        Assert.Equal(TestKey, request.Headers.Authorization.Parameter);
        Assert.False(request.Headers.Contains("X-Project-ID"));
        Assert.Equal("""{"query":"Who is Leo Messi?"}""", handler.Bodies[0]);
    }

    [Fact]
    public async Task GetSearch_SerializesEveryOption()
    {
        var (client, handler) = Create(Json(ReadFixture("Search/search_news.json")));

        await client.Search.GetSearch(new TavilySearchRequest("rates")
        {
            SearchDepth = TavilySearchDepth.UltraFast,
            ChunksPerSource = 2,
            MaxResults = 5,
            Topic = TavilyTopic.News,
            TimeRange = TimeRange.Week,
            StartDate = new DateOnly(2025, 1, 2),
            EndDate = new DateOnly(2025, 3, 4),
            IncludePublishedDate = true,
            FilterByPublishedDate = true,
            MaxAgeHours = 24,
            IncludeAnswer = TavilyAnswerMode.Advanced,
            IncludeRawContent = TavilyContentFormat.Text,
            IncludeImages = true,
            IncludeImageDescriptions = true,
            IncludeFavicon = true,
            IncludeDomains = ["reuters.com", " ", "apnews.com "],
            ExcludeDomains = [],
            IncludeDomainsMode = TavilyDomainsMode.Prefer,
            Country = "United States",
            Language = "en",
            FilterByLanguage = true,
            AutoParameters = false,
            ExactMatch = true,
            IncludeUsage = true,
            SafeSearch = true,
        }, Ct);

        var body = Body(handler.Bodies[0]);
        Assert.Equal("rates", body.GetProperty("query").GetString());
        Assert.Equal("ultra-fast", body.GetProperty("search_depth").GetString());
        Assert.Equal(2, body.GetProperty("chunks_per_source").GetInt32());
        Assert.Equal(5, body.GetProperty("max_results").GetInt32());
        Assert.Equal("news", body.GetProperty("topic").GetString());
        Assert.Equal("week", body.GetProperty("time_range").GetString());
        Assert.Equal("2025-01-02", body.GetProperty("start_date").GetString());
        Assert.Equal("2025-03-04", body.GetProperty("end_date").GetString());
        Assert.True(body.GetProperty("include_published_date").GetBoolean());
        Assert.True(body.GetProperty("filter_by_published_date").GetBoolean());
        Assert.Equal(24, body.GetProperty("max_age_hours").GetInt32());
        Assert.Equal("advanced", body.GetProperty("include_answer").GetString());
        Assert.Equal("text", body.GetProperty("include_raw_content").GetString());
        Assert.True(body.GetProperty("include_images").GetBoolean());
        Assert.True(body.GetProperty("include_image_descriptions").GetBoolean());
        Assert.True(body.GetProperty("include_favicon").GetBoolean());
        Assert.Equal(["reuters.com", "apnews.com"], body.GetProperty("include_domains").EnumerateArray().Select(e => e.GetString()));
        Assert.False(body.TryGetProperty("exclude_domains", out _));
        Assert.Equal("prefer", body.GetProperty("include_domains_mode").GetString());
        Assert.Equal("united states", body.GetProperty("country").GetString());
        Assert.Equal("en", body.GetProperty("language").GetString());
        Assert.True(body.GetProperty("filter_by_language").GetBoolean());
        Assert.False(body.GetProperty("auto_parameters").GetBoolean());
        Assert.True(body.GetProperty("exact_match").GetBoolean());
        Assert.True(body.GetProperty("include_usage").GetBoolean());
        Assert.True(body.GetProperty("safe_search").GetBoolean());
    }

    [Fact]
    public async Task ProjectId_IsSentAsHeader()
    {
        var options = Options();
        options.ProjectId = "proj-42";
        var (client, handler) = Create(Json(ReadFixture("Usage/usage.json")), options);

        await client.Usage.GetUsage(Ct);

        Assert.Equal("proj-42", Assert.Single(handler.Requests[0].Headers.GetValues("X-Project-ID")));
    }

    [Fact]
    public async Task GetExtract_PostsUrlsAndOptions()
    {
        var (client, handler) = Create(Json(ReadFixture("Extract/extract_partial.json")));

        var response = await client.Extract.GetExtract(new TavilyExtractRequest("https://example.com/article", "https://example.com/unavailable")
        {
            Query = "pricing",
            ChunksPerSource = 4,
            ExtractDepth = TavilyExtractDepth.Advanced,
            Format = TavilyContentFormat.Text,
            IncludeImages = true,
            IncludeFavicon = true,
            IncludePublishedDate = true,
            Timeout = TimeSpan.FromSeconds(12.5),
            IncludeUsage = true,
        }, Ct);

        Assert.Single(response!.FailedResults);
        Assert.Equal("https://tavily.test/extract", handler.Requests[0].RequestUri!.AbsoluteUri);
        var body = Body(handler.Bodies[0]);
        Assert.Equal(2, body.GetProperty("urls").GetArrayLength());
        Assert.Equal("pricing", body.GetProperty("query").GetString());
        Assert.Equal(4, body.GetProperty("chunks_per_source").GetInt32());
        Assert.Equal("advanced", body.GetProperty("extract_depth").GetString());
        Assert.Equal("text", body.GetProperty("format").GetString());
        Assert.True(body.GetProperty("include_images").GetBoolean());
        Assert.True(body.GetProperty("include_favicon").GetBoolean());
        Assert.True(body.GetProperty("include_published_date").GetBoolean());
        Assert.Equal(12.5, body.GetProperty("timeout").GetDouble());
        Assert.True(body.GetProperty("include_usage").GetBoolean());
    }

    [Fact]
    public async Task GetExtract_FromUrlList_SendsOnlyUrls()
    {
        var (client, handler) = Create(Json(ReadFixture("Extract/extract_partial.json")));

        await client.Extract.GetExtract(["https://example.com/article"], Ct);

        Assert.Equal("""{"urls":["https://example.com/article"]}""", handler.Bodies[0]);
    }

    [Fact]
    public async Task GetCrawl_PostsSiteOptions()
    {
        var (client, handler) = Create(Json(ReadFixture("Crawl/crawl_docs.json")));

        var response = await client.Crawl.GetCrawl(new TavilyCrawlRequest("docs.tavily.com")
        {
            Instructions = "Find SDK pages",
            ChunksPerSource = 2,
            MaxDepth = 2,
            MaxBreadth = 10,
            Limit = 25,
            SelectPaths = ["/sdk/.*"],
            SelectDomains = ["^docs\\.tavily\\.com$"],
            ExcludePaths = ["/private/.*"],
            ExcludeDomains = ["^ads\\."],
            AllowExternal = false,
            IncludeImages = true,
            ExtractDepth = TavilyExtractDepth.Basic,
            Format = TavilyContentFormat.Markdown,
            IncludeFavicon = true,
            Timeout = TimeSpan.FromSeconds(90),
            IncludeUsage = true,
        }, Ct);

        Assert.Equal(2, response!.Results.Count);
        Assert.Equal("https://tavily.test/crawl", handler.Requests[0].RequestUri!.AbsoluteUri);
        var body = Body(handler.Bodies[0]);
        Assert.Equal("docs.tavily.com", body.GetProperty("url").GetString());
        Assert.Equal("Find SDK pages", body.GetProperty("instructions").GetString());
        Assert.Equal(2, body.GetProperty("chunks_per_source").GetInt32());
        Assert.Equal(2, body.GetProperty("max_depth").GetInt32());
        Assert.Equal(10, body.GetProperty("max_breadth").GetInt32());
        Assert.Equal(25, body.GetProperty("limit").GetInt32());
        Assert.Equal("/sdk/.*", body.GetProperty("select_paths")[0].GetString());
        Assert.Equal("^docs\\.tavily\\.com$", body.GetProperty("select_domains")[0].GetString());
        Assert.Equal("/private/.*", body.GetProperty("exclude_paths")[0].GetString());
        Assert.Equal("^ads\\.", body.GetProperty("exclude_domains")[0].GetString());
        Assert.False(body.GetProperty("allow_external").GetBoolean());
        Assert.True(body.GetProperty("include_images").GetBoolean());
        Assert.Equal("basic", body.GetProperty("extract_depth").GetString());
        Assert.Equal("markdown", body.GetProperty("format").GetString());
        Assert.True(body.GetProperty("include_favicon").GetBoolean());
        Assert.Equal(90, body.GetProperty("timeout").GetDouble());
        Assert.True(body.GetProperty("include_usage").GetBoolean());
    }

    [Fact]
    public async Task GetMap_SendsNoCrawlOnlyFields()
    {
        var (client, handler) = Create(Json(ReadFixture("Map/map_docs.json")));

        var response = await client.Map.GetMap(new TavilyMapRequest("docs.tavily.com") { MaxDepth = 3, Limit = 100 }, Ct);

        Assert.Equal(3, response!.Results.Count);
        Assert.Equal("https://tavily.test/map", handler.Requests[0].RequestUri!.AbsoluteUri);
        Assert.Equal("""{"url":"docs.tavily.com","max_depth":3,"limit":100}""", handler.Bodies[0]);
    }

    [Fact]
    public async Task GetUsage_IsAGetWithoutBody()
    {
        var (client, handler) = Create(Json(ReadFixture("Usage/usage.json")));

        var usage = await client.Usage.GetUsage(Ct);

        Assert.Equal("Bootstrap", usage!.Account!.CurrentPlan);
        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("https://tavily.test/usage", request.RequestUri!.AbsoluteUri);
        Assert.Null(handler.Bodies[0]);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, """{"detail":{"error":"Unauthorized: missing or invalid API key."}}""", typeof(AuthenticationFailedException))]
    [InlineData((HttpStatusCode)432, """{"detail":{"error":"This request exceeds your plan's set usage limit. Please upgrade your plan or contact support@tavily.com"}}""", typeof(QuotaExceededException))]
    [InlineData((HttpStatusCode)433, """{"detail":{"error":"This request exceeds the pay-as-you-go limit."}}""", typeof(QuotaExceededException))]
    [InlineData(HttpStatusCode.PaymentRequired, "", typeof(QuotaExceededException))]
    [InlineData(HttpStatusCode.TooManyRequests, """{"detail":{"error":"Your request has been blocked due to excessive requests. Please reduce the rate of requests."}}""", typeof(RateLimitedException))]
    [InlineData(HttpStatusCode.BadRequest, """{"detail":{"error":"Invalid topic. Must be 'general' or 'news'."}}""", typeof(InvalidSearchRequestException))]
    [InlineData(HttpStatusCode.Forbidden, """{"detail":{"error":"[403] URL is not supported"}}""", typeof(InvalidSearchRequestException))]
    [InlineData(HttpStatusCode.UnprocessableEntity, """{"detail":[{"type":"missing","loc":["body","query"],"msg":"Field required","input":{}}]}""", typeof(InvalidSearchRequestException))]
    [InlineData((HttpStatusCode)434, """{"detail":{"error":"Live content fetching is temporarily unavailable."}}""", typeof(ProviderUnavailableException))]
    [InlineData(HttpStatusCode.InternalServerError, """{"detail":{"error":"Internal Server Error"}}""", typeof(ProviderUnavailableException))]
    [InlineData(HttpStatusCode.BadGateway, "<html>bad gateway</html>", typeof(ProviderUnavailableException))]
    [InlineData(HttpStatusCode.OK, """{"detail":{"error":"Unauthorized: missing or invalid API key."}}""", typeof(AuthenticationFailedException))]
    [InlineData(HttpStatusCode.OK, """{"detail":{"error":"This request exceeds your plan's set usage limit."}}""", typeof(QuotaExceededException))]
    public async Task Search_Failure_MapsToSharedErrorFamily(HttpStatusCode status, string body, Type expected)
    {
        var (client, _) = Create(Json(body, status));

        var ex = await Assert.ThrowsAnyAsync<WebSearchException>(() => client.Search.GetSearch("q", Ct));

        Assert.IsType(expected, ex);
        Assert.Equal("tavily", ex.Provider);
        Assert.DoesNotContain(TestKey, ex.Message);
    }

    [Fact]
    public async Task Search_ValidationError_MessageNamesTheField()
    {
        var (client, _) = Create(Json("""{"detail":[{"type":"missing","loc":["body","query"],"msg":"Field required"}]}""", HttpStatusCode.UnprocessableEntity));

        var ex = await Assert.ThrowsAsync<InvalidSearchRequestException>(() => client.Search.GetSearch("q", Ct));

        Assert.Contains("body.query: Field required", ex.Message);
        Assert.Contains("HTTP 422", ex.Message);
    }

    [Fact]
    public async Task Extract_AllUrlsInvalid_ListsFailures()
    {
        var (client, _) = Create(Json("""{"detail":{"error":"All URLs failed validation.","failed_results":[{"url":"notaurl","error":"Validation Error: Invalid URL format"}]}}""", HttpStatusCode.BadRequest));

        var ex = await Assert.ThrowsAsync<InvalidSearchRequestException>(() => client.Extract.GetExtract(["notaurl"], Ct));

        Assert.Contains("All URLs failed validation.", ex.Message);
        Assert.Contains("notaurl: Validation Error: Invalid URL format", ex.Message);
    }

    [Fact]
    public async Task Search_RateLimited_CarriesRetryAfter()
    {
        var response = Json("""{"detail":{"error":"Too many requests."}}""", HttpStatusCode.TooManyRequests);
        response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(30));
        var (client, _) = Create(response);

        var ex = await Assert.ThrowsAsync<RateLimitedException>(() => client.Search.GetSearch("q", Ct));

        Assert.Equal(TimeSpan.FromSeconds(30), ex.RetryAfter);
    }

    [Fact]
    public async Task Search_NoResults_ReturnsEmptyResponse()
    {
        var (client, _) = Create(Json(ReadFixture("Search/search_no_results.json")));

        var response = await client.Search.GetSearch("nothing", Ct);

        Assert.NotNull(response);
        Assert.Empty(response.Results);
        Assert.Null(response.Answer);
    }

    [Fact]
    public async Task Search_NetworkFailure_ThrowsProviderUnavailable()
    {
        var client = CreateThrowing(new HttpRequestException("connection refused"));

        var ex = await Assert.ThrowsAsync<ProviderUnavailableException>(() => client.Search.GetSearch("q", Ct));

        Assert.IsType<HttpRequestException>(ex.InnerException);
    }

    [Fact]
    public async Task Search_Timeout_ThrowsProviderUnavailable()
    {
        var client = CreateThrowing(new TaskCanceledException("timed out", new TimeoutException()));

        await Assert.ThrowsAsync<ProviderUnavailableException>(() => client.Search.GetSearch("q", Ct));
    }

    [Fact]
    public async Task Search_CallerCancellation_IsNotWrapped()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var client = CreateThrowing(new TaskCanceledException());

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.Search.GetSearch("q", cts.Token));
    }

    [Theory]
    [InlineData("this is not json")]
    [InlineData("""{"results":"oops"}""")]
    [InlineData("")]
    public async Task Search_BadJson_ThrowsProviderResponseException(string body)
    {
        var (client, _) = Create(Json(body));

        await Assert.ThrowsAsync<ProviderResponseException>(() => client.Search.GetSearch("q", Ct));
    }

    [Fact]
    public async Task JsonLogger_ReceivesBodies_EvenOnFailure()
    {
        List<string> captured = [];
        const string error = """{"detail":{"error":"Unauthorized: missing or invalid API key."}}""";
        var (client, _) = Create(Json(error, HttpStatusCode.Unauthorized), Options(captured.Add));

        await Assert.ThrowsAsync<AuthenticationFailedException>(() => client.Usage.GetUsage(Ct));

        Assert.Equal(error, Assert.Single(captured));
    }

    [Fact]
    public void Constructor_RequiresApiKey()
    {
        Assert.ThrowsAny<ArgumentException>(() => new TavilyAPI(" "));
        Assert.Throws<ArgumentException>(() => new TavilyAPI(new HttpClient(), new TavilyOptions()));
    }

    [Fact]
    public void Constructor_WithKey_DoesNotModifyGivenOptions()
    {
        var options = new TavilyOptions { Timeout = TimeSpan.FromSeconds(5) };

        _ = new TavilyAPI("tvly-key", options);

        Assert.Null(options.ApiKey);
    }

    [Fact]
    public void RequestBody_HasNoNullMembers()
    {
        var json = JsonSerializer.Serialize(SearchBody.From(new TavilySearchRequest("q")), TavilyJsonContext.Default.SearchBody);

        Assert.Equal("""{"query":"q"}""", json);
    }
}
