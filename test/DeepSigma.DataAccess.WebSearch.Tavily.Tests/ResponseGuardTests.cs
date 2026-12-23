using System.Net;
using System.Text.Json;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using Xunit;

namespace DeepSigma.DataAccess.WebSearch.Tavily.Tests;

public class ResponseGuardTests
{
    [Theory]
    [InlineData("""{"detail":{"error":"Unauthorized: missing or invalid API key."}}""", typeof(AuthenticationFailedException))]
    [InlineData("""{"detail":{"error":"This request exceeds your plan's set usage limit. Please upgrade your plan."}}""", typeof(QuotaExceededException))]
    [InlineData("""{"detail":{"error":"Your request has been blocked due to excessive requests."}}""", typeof(RateLimitedException))]
    [InlineData("""{"detail":{"error":"Internal Server Error"}}""", typeof(ProviderUnavailableException))]
    [InlineData("""{"detail":{"error":"Invalid topic."}}""", typeof(InvalidSearchRequestException))]
    [InlineData("""{"detail":"Not Found"}""", typeof(InvalidSearchRequestException))]
    [InlineData("""{"detail":[{"loc":["body","query"],"msg":"Field required"}]}""", typeof(InvalidSearchRequestException))]
    [InlineData("""{"error":"Something went wrong"}""", typeof(InvalidSearchRequestException))]
    public void Check_ThrowsOnErrorBodies(string json, Type expected)
    {
        var ex = Assert.ThrowsAny<WebSearchException>(() => TavilyResponseGuard.Check(json));
        Assert.IsType(expected, ex);
        Assert.Equal("tavily", ex.Provider);

        using var document = JsonDocument.Parse(json);
        Assert.IsType(expected, Assert.ThrowsAny<WebSearchException>(() => TavilyResponseGuard.Guard(document.RootElement)));
    }

    [Theory]
    [InlineData("""{"query":"q","results":[]}""")]
    [InlineData("""{"key":{"usage":1},"account":{}}""")]
    [InlineData("""{"detail":null}""")]
    [InlineData("[]")]
    [InlineData("not json")]
    [InlineData("")]
    public void Check_IgnoresNonErrors(string json) => TavilyResponseGuard.Check(json);

    [Theory]
    [InlineData(401, typeof(AuthenticationFailedException))]
    [InlineData(402, typeof(QuotaExceededException))]
    [InlineData(432, typeof(QuotaExceededException))]
    [InlineData(433, typeof(QuotaExceededException))]
    [InlineData(429, typeof(RateLimitedException))]
    [InlineData(400, typeof(InvalidSearchRequestException))]
    [InlineData(403, typeof(InvalidSearchRequestException))]
    [InlineData(404, typeof(InvalidSearchRequestException))]
    [InlineData(422, typeof(InvalidSearchRequestException))]
    [InlineData(434, typeof(ProviderUnavailableException))]
    [InlineData(500, typeof(ProviderUnavailableException))]
    [InlineData(503, typeof(ProviderUnavailableException))]
    public void ToException_ByStatus(int status, Type expected)
    {
        // The status wins over a misleading message.
        var ex = TavilyResponseGuard.ToException("Unauthorized usage limit", (HttpStatusCode)status, TimeSpan.FromSeconds(3));

        Assert.IsType(expected, ex);
        Assert.Contains($"HTTP {status}", ex.Message);
        if (ex is RateLimitedException limited)
            Assert.Equal(TimeSpan.FromSeconds(3), limited.RetryAfter);
    }

    [Fact]
    public void ToException_WithoutMessage_StillDescribesStatus() =>
        Assert.Equal("Tavily returned HTTP 500.", TavilyResponseGuard.ToException(null, HttpStatusCode.InternalServerError, null).Message);
}
