using Xunit;
using static DeepSigma.DataAccess.WebSearch.SerpApi.Tests.TestConfig;

namespace DeepSigma.DataAccess.WebSearch.SerpApi.Tests;

/// <summary>Parses the saved responses under <c>Data/</c> (see <c>Data/README.md</c> for where they come from).</summary>
public class FixtureParsingTests
{
    [Fact]
    public void GoogleSearch_ParsesEveryTypedBlock()
    {
        var response = SearchData.GetGoogleSearchFromJson(ReadFixture("Search/google_coffee.json"));

        Assert.NotNull(response);
        Assert.Equal("Success", response.SearchMetadata!.Status);
        Assert.False(string.IsNullOrEmpty(response.SearchMetadata.Id));
        Assert.True(response.SearchMetadata.TotalTimeTaken > 0);
        Assert.Equal("google", response.SearchParameters!["engine"].GetString());
        Assert.True(response.SearchInformation!.TotalResults > 0);

        Assert.NotEmpty(response.OrganicResults);
        Assert.All(response.OrganicResults, r =>
        {
            Assert.True(r.Position >= 1);
            Assert.False(string.IsNullOrEmpty(r.Title));
            Assert.StartsWith("http", r.Link);
        });
        var first = response.OrganicResults[0];
        Assert.NotEmpty(first.Sitelinks!.Inline!);
        Assert.True(first.AdditionalData!.ContainsKey("rich_snippet"));

        Assert.False(string.IsNullOrEmpty(response.AnswerBox!.Type));
        Assert.Equal("Coffee", response.KnowledgeGraph!.Title);
        Assert.Equal("Wikipedia", response.KnowledgeGraph.Source!.Name);
        Assert.True(response.KnowledgeGraph.AdditionalData!.ContainsKey("region_of_origin"));
        Assert.NotEmpty(response.RelatedQuestions);
        Assert.All(response.RelatedQuestions, q => Assert.False(string.IsNullOrEmpty(q.Question)));

        Assert.Equal(1, response.Pagination!.Current);
        Assert.NotEmpty(response.Pagination.OtherPages!);
        Assert.StartsWith("https://serpapi.com/search.json", response.SerpApiPagination!.NextLink);
        Assert.Null(response.Error);
    }

    [Fact]
    public void GenericSearch_ParsesOtherEngines()
    {
        var response = SearchData.GetSearchFromJson(ReadFixture("Search/bing_coffee.json"));

        Assert.NotNull(response);
        Assert.Equal("bing", response.SearchParameters!["engine"].GetString());
        Assert.NotEmpty(response.OrganicResults);
    }

    [Fact]
    public void NoResults_ParsesAsEmpty()
    {
        var response = SearchData.GetGoogleSearchFromJson(ReadFixture("Search/google_no_results.json"));

        Assert.NotNull(response);
        Assert.Empty(response.OrganicResults);
        Assert.Empty(response.RelatedQuestions);
        Assert.Equal("Fully empty", response.SearchInformation!.OrganicResultsState);
    }

    [Fact]
    public void Account_Parses()
    {
        var account = AccountData.GetAccountFromJson(ReadFixture("Account/account.json"));

        Assert.NotNull(account);
        Assert.False(string.IsNullOrEmpty(account.AccountId));
        Assert.False(string.IsNullOrEmpty(account.PlanName));
        Assert.True(account.SearchesPerMonth > 0);
        Assert.NotNull(account.TotalSearchesLeft);
        Assert.NotNull(account.AccountRateLimitPerHour);
    }

    [Fact]
    public void Locations_Parse()
    {
        var locations = LocationsData.GetLocationsFromJson(ReadFixture("Locations/locations_austin.json"));

        Assert.NotNull(locations);
        Assert.NotEmpty(locations);
        Assert.All(locations, l =>
        {
            Assert.False(string.IsNullOrEmpty(l.CanonicalName));
            Assert.Equal(2, l.CountryCode!.Length);
        });
        Assert.Equal(2, locations[0].Gps!.Count);
    }

    [Fact]
    public void QuotedNumbers_AreAccepted()
    {
        var response = SearchData.GetSearchFromJson("""{"search_information":{"total_results":"1234"},"organic_results":[{"position":"2","link":"https://a.test"}]}""");

        Assert.Equal(1234, response!.SearchInformation!.TotalResults);
        Assert.Equal(2, response.OrganicResults[0].Position);
    }
}
