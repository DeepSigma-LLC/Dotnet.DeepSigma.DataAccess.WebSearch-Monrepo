using System.Text.Json;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using Xunit;

namespace DeepSigma.DataAccess.WebSearch.Serper.Tests;

public class ResponseGuardTests
{
    [Theory]
    [InlineData("""{"searchParameters":{"q":"x"},"organic":[]}""")]
    [InlineData("""{"searchParameters":{"q":"x"},"message":"informational"}""")]
    [InlineData("""{"statusCode":200,"organic":[]}""")]
    [InlineData("[]")]
    [InlineData("not json")]
    [InlineData("")]
    public void Check_AllowsNonErrors(string json)
    {
        SerperResponseGuard.Check(json);
    }

    [Theory]
    [InlineData("""{"message":"Unauthorized.","statusCode":403}""", typeof(AuthenticationFailedException))]
    [InlineData("""{"message":"Not enough credits","statusCode":400}""", typeof(QuotaExceededException))]
    [InlineData("""{"message":"Query not allowed","statusCode":400}""", typeof(InvalidSearchRequestException))]
    [InlineData("""{"statusCode":500}""", typeof(ProviderUnavailableException))]
    [InlineData("""{"error":"Something went wrong"}""", typeof(InvalidSearchRequestException))]
    public void Check_ThrowsOnErrorShape(string json, Type expected)
    {
        var ex = Assert.ThrowsAny<WebSearchException>(() => SerperResponseGuard.Check(json));
        Assert.IsType(expected, ex);

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement.Clone();
        Assert.IsType(expected, Assert.ThrowsAny<WebSearchException>(() => SerperResponseGuard.Guard(root)));
    }
}
