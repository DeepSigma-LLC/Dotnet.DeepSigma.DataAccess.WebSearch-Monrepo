using System.Net;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using Xunit;
using static DeepSigma.DataAccess.WebSearch.Brave.Tests.TestConfig;

namespace DeepSigma.DataAccess.WebSearch.Brave.Tests;

/// <summary>Status and Brave error code → shared <see cref="WebSearchException"/> mapping, through the real client.</summary>
public class ErrorMappingTests
{
    private static async Task<WebSearchException> SearchFailure(HttpResponseMessage response)
    {
        var (client, _) = Create(response);
        return await Assert.ThrowsAnyAsync<WebSearchException>(
            () => client.Web.GetWebSearch("test", cancellationToken: TestContext.Current.CancellationToken));
    }

    private static string ErrorBody(string code, int status) =>
        $$$"""{"type":"ErrorResponse","time":1766480000,"error":{"id":"x","status":{{{status}}},"code":"{{{code}}}","detail":"detail for {{{code}}}"}}""";

    [Fact]
    public async Task InvalidKey_Http422_IsAuthenticationFailure()
    {
        var ex = await SearchFailure(Json(Fixture("Errors/subscription_token_invalid.json"), HttpStatusCode.UnprocessableEntity));

        var auth = Assert.IsType<AuthenticationFailedException>(ex);
        Assert.Equal("brave", auth.Provider);
        Assert.Contains("SUBSCRIPTION_TOKEN_INVALID", auth.Message);
        Assert.Contains("invalid", auth.Message);
    }

    [Fact]
    public async Task RateLimited_Http429_CarriesRetryAfterFromRateLimitReset()
    {
        var response = Json(Fixture("Errors/rate_limited.json"), HttpStatusCode.TooManyRequests);
        response.Headers.TryAddWithoutValidation("X-RateLimit-Reset", "2, 1419704");

        var ex = Assert.IsType<RateLimitedException>(await SearchFailure(response));

        Assert.Equal(TimeSpan.FromSeconds(2), ex.RetryAfter);
    }

    [Fact]
    public async Task RateLimited_WithoutHeaders_DefaultsRetryAfterToOneSecond()
    {
        var ex = Assert.IsType<RateLimitedException>(
            await SearchFailure(Json(ErrorBody("RATE_LIMITED", 429), HttpStatusCode.TooManyRequests)));

        Assert.Equal(TimeSpan.FromSeconds(1), ex.RetryAfter);
    }

    [Fact]
    public async Task QuotaLimited_Http429_IsQuotaExceeded()
    {
        var ex = await SearchFailure(Json(Fixture("Errors/quota_limited.json"), HttpStatusCode.TooManyRequests));

        Assert.IsType<QuotaExceededException>(ex);
    }

    [Fact]
    public async Task OptionNotInPlan_IsConfigurationFailure()
    {
        var ex = await SearchFailure(Json(Fixture("Errors/option_not_in_plan.json"), HttpStatusCode.BadRequest));

        Assert.IsType<ProviderConfigurationException>(ex);
    }

    [Theory]
    [InlineData("SUBSCRIPTION_NOT_FOUND", 404, typeof(AuthenticationFailedException))]
    [InlineData("RESOURCE_NOT_ALLOWED", 403, typeof(AuthenticationFailedException))]
    [InlineData("USAGE_LIMIT_EXCEEDED", 402, typeof(QuotaExceededException))]
    [InlineData("CREDIT_EXHAUSTED", 402, typeof(QuotaExceededException))]
    [InlineData("API_VERSION_NOT_FOUND", 404, typeof(ProviderConfigurationException))]
    [InlineData("INVALID_URL", 400, typeof(InvalidSearchRequestException))]
    [InlineData("INTERNAL", 500, typeof(ProviderUnavailableException))]
    [InlineData("SOMETHING_NEW", 422, typeof(InvalidSearchRequestException))]
    public async Task ErrorCode_MapsToSharedException(string code, int status, Type expected)
    {
        var ex = await SearchFailure(Json(ErrorBody(code, status), (HttpStatusCode)status));

        Assert.IsType(expected, ex);
        Assert.Contains($"detail for {code}", ex.Message);
    }

    [Theory]
    [InlineData(400, typeof(InvalidSearchRequestException))]
    [InlineData(401, typeof(AuthenticationFailedException))]
    [InlineData(402, typeof(QuotaExceededException))]
    [InlineData(403, typeof(AuthenticationFailedException))]
    [InlineData(404, typeof(ProviderConfigurationException))]
    [InlineData(422, typeof(InvalidSearchRequestException))]
    [InlineData(429, typeof(RateLimitedException))]
    [InlineData(500, typeof(ProviderUnavailableException))]
    [InlineData(502, typeof(ProviderUnavailableException))]
    [InlineData(503, typeof(ProviderUnavailableException))]
    public async Task StatusWithoutBraveBody_MapsByStatus(int status, Type expected)
    {
        var ex = await SearchFailure(new HttpResponseMessage((HttpStatusCode)status) { Content = new StringContent("<html>oops</html>") });

        Assert.IsType(expected, ex);
        Assert.Contains($"HTTP {status}", ex.Message);
    }

    [Fact]
    public async Task NetworkFailure_IsUnavailable()
    {
        var client = CreateThrowing(new HttpRequestException("connection refused"));

        var ex = await Assert.ThrowsAsync<ProviderUnavailableException>(
            () => client.Web.GetWebSearch("test", cancellationToken: TestContext.Current.CancellationToken));

        Assert.IsType<HttpRequestException>(ex.InnerException);
    }

    [Fact]
    public async Task Timeout_IsUnavailable()
    {
        var client = CreateThrowing(new TaskCanceledException("timed out", new TimeoutException()));

        await Assert.ThrowsAsync<ProviderUnavailableException>(
            () => client.Web.GetWebSearch("test", cancellationToken: TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task CallerCancellation_IsNotWrapped()
    {
        var (client, _) = Create(Json("{}"));
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.Web.GetWebSearch("test", cancellationToken: cts.Token));
    }

    [Theory]
    [InlineData("not json at all")]
    [InlineData("{\"web\": {\"results\": \"oops\"}}")]
    public async Task MalformedJson_IsResponseException(string body)
    {
        var ex = await SearchFailure(Json(body));

        Assert.IsType<ProviderResponseException>(ex);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    public async Task EmptyBody_IsResponseException(string body)
    {
        Assert.IsType<ProviderResponseException>(await SearchFailure(Json(body)));
    }

    [Fact]
    public async Task ErrorBodyInsideHttp200_IsCaughtByGuard()
    {
        var ex = await SearchFailure(Json(Fixture("Errors/subscription_token_invalid.json")));

        Assert.IsType<AuthenticationFailedException>(ex);
    }

    [Fact]
    public void ResponseGuard_IgnoresNormalJsonAndNonJson()
    {
        BraveResponseGuard.Check(Fixture("Web/web_search.json"));
        BraveResponseGuard.Check("not json");
        BraveResponseGuard.Check("[]");
        BraveResponseGuard.Check("");
    }

    [Fact]
    public void ResponseGuard_ThrowsOnErrorBody()
    {
        Assert.Throws<QuotaExceededException>(() => BraveResponseGuard.Check(Fixture("Errors/quota_limited.json")));
    }

    [Fact]
    public void RateLimitReset_ReadsFirstWindowCaseInsensitively()
    {
        Dictionary<string, IReadOnlyList<string>> headers = new() { ["x-ratelimit-reset"] = ["1, 1419704"] };

        Assert.Equal(TimeSpan.FromSeconds(1), BraveErrorMapper.RateLimitReset(headers));
        Assert.Null(BraveErrorMapper.RateLimitReset(new Dictionary<string, IReadOnlyList<string>> { ["X-RateLimit-Reset"] = ["soon"] }));
        Assert.Null(BraveErrorMapper.RateLimitReset(null));
    }
}
