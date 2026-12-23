using System.Net;
using System.Text;

namespace DeepSigma.DataAccess.WebSearch.Brave.Tests;

/// <summary>Shared helpers: fixture loading and client construction over a fake handler.</summary>
internal static class TestConfig
{
    /// <summary>The fixture folder, copied next to the test assembly.</summary>
    public static string DataDirectory => Path.Combine(AppContext.BaseDirectory, "Data");

    public static string Fixture(string relativePath) => File.ReadAllText(Path.Combine(DataDirectory, relativePath));

    public const string TestKey = "test-key-123";

    public static BraveOptions Options() => new() { ApiKey = TestKey };

    public static (BraveSearchAPI Client, FakeHttpMessageHandler Handler) Create(HttpResponseMessage response, BraveOptions? options = null)
    {
        var handler = new FakeHttpMessageHandler(response);
        return (new BraveSearchAPI(new HttpClient(handler), options ?? Options()), handler);
    }

    /// <summary>A client whose handler builds a fresh response for every request.</summary>
    public static (BraveSearchAPI Client, FakeHttpMessageHandler Handler) Create(Func<HttpResponseMessage> respond, BraveOptions? options = null)
    {
        var handler = new FakeHttpMessageHandler(_ => respond());
        return (new BraveSearchAPI(new HttpClient(handler), options ?? Options()), handler);
    }

    public static BraveSearchAPI CreateThrowing(Exception exception) =>
        new(new HttpClient(new FakeHttpMessageHandler(exception)), Options());

    public static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
}
