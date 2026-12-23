using System.Net;
using System.Text.Json;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using Xunit;

namespace DeepSigma.DataAccess.WebSearch.SerpApi.Tests;

public class ResponseGuardTests
{
    [Theory]
    [InlineData("Invalid API key. Your API key should be here: https://serpapi.com/manage-api-key", typeof(AuthenticationFailedException))]
    [InlineData("Your account has run out of searches.", typeof(QuotaExceededException))]
    [InlineData("You have exceeded the hourly throughput limit for your plan.", typeof(RateLimitedException))]
    [InlineData("We couldn't get valid results for this search. Please try again later.", typeof(ProviderUnavailableException))]
    [InlineData("Missing query `q` parameter.", typeof(InvalidSearchRequestException))]
    [InlineData("Unsupported `xyz` location - location parameter.", typeof(InvalidSearchRequestException))]
    public void Check_InBodyError_ThrowsByMessage(string message, Type expected)
    {
        var json = JsonSerializer.Serialize(new Dictionary<string, string> { ["error"] = message });

        var ex = Assert.ThrowsAny<WebSearchException>(() => SerpApiResponseGuard.Check(json));

        Assert.IsType(expected, ex);
        Assert.Equal("serpapi", ex.Provider);
        Assert.Contains(message, ex.Message);
    }

    [Theory]
    [InlineData("""{"error":"Google hasn't returned any results for this query."}""")]
    [InlineData("""{"error":"Bing hasn't returned any results for this query."}""")]
    [InlineData("""{"organic_results":[]}""")]
    [InlineData("""[{"id":"1"}]""")]
    [InlineData("""{"error":""}""")]
    [InlineData("not json")]
    [InlineData("")]
    public void Check_NoError_DoesNotThrow(string json)
    {
        SerpApiResponseGuard.Check(json);
    }

    [Fact]
    public void Guard_DelegateChecksJsonElement()
    {
        using var doc = JsonDocument.Parse("""{"error":"Invalid API key."}""");

        Assert.Throws<AuthenticationFailedException>(() => SerpApiResponseGuard.Guard(doc.RootElement));
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, typeof(AuthenticationFailedException))]
    [InlineData(HttpStatusCode.Forbidden, typeof(AuthenticationFailedException))]
    [InlineData(HttpStatusCode.PaymentRequired, typeof(QuotaExceededException))]
    [InlineData(HttpStatusCode.TooManyRequests, typeof(RateLimitedException))]
    [InlineData(HttpStatusCode.BadRequest, typeof(InvalidSearchRequestException))]
    [InlineData(HttpStatusCode.NotFound, typeof(InvalidSearchRequestException))]
    [InlineData(HttpStatusCode.Gone, typeof(InvalidSearchRequestException))]
    [InlineData(HttpStatusCode.InternalServerError, typeof(ProviderUnavailableException))]
    [InlineData(HttpStatusCode.ServiceUnavailable, typeof(ProviderUnavailableException))]
    public void ToException_WithoutRecognizedMessage_MapsByStatus(HttpStatusCode status, Type expected)
    {
        Assert.IsType(expected, SerpApiResponseGuard.ToException(null, status, null));
    }

    [Fact]
    public void ToException_OutOfSearchesOn429_IsQuotaNotRateLimit()
    {
        var ex = SerpApiResponseGuard.ToException("Your account has run out of searches.", HttpStatusCode.TooManyRequests, TimeSpan.FromSeconds(5));

        Assert.IsType<QuotaExceededException>(ex);
    }
}
