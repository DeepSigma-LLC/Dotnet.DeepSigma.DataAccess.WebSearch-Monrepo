using Xunit;

namespace DeepSigma.DataAccess.WebSearch.Tavily.Tests;

public class TavilyCountriesTests
{
    [Theory]
    [InlineData("US", "united states")]
    [InlineData("us", "united states")]
    [InlineData("GB", "united kingdom")]
    [InlineData("UK", "united kingdom")]
    [InlineData("KR", "south korea")]
    [InlineData("CZ", "czech republic")]
    [InlineData(" de ", "germany")]
    [InlineData("XX", null)]
    [InlineData("AQ", null)]
    [InlineData(null, null)]
    public void FromIsoCode(string? code, string? expected) => Assert.Equal(expected, TavilyCountries.FromIsoCode(code));

    [Theory]
    [InlineData("FR", "france")]
    [InlineData("United States", "united states")]
    [InlineData("bosnia and herzegovina", "bosnia and herzegovina")]
    [InlineData("Atlantis", null)]
    [InlineData("", null)]
    public void Resolve(string? value, string? expected) => Assert.Equal(expected, TavilyCountries.Resolve(value));

    [Fact]
    public void SupportedNames_MatchTavilysList()
    {
        Assert.Equal(166, TavilyCountries.SupportedNames.Count);
        Assert.All(TavilyCountries.SupportedNames, n => Assert.Equal(n.ToLowerInvariant(), n));
    }
}
