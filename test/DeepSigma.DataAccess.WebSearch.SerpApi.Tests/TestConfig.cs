using System.Net;
using System.Text;

namespace DeepSigma.DataAccess.WebSearch.SerpApi.Tests;

/// <summary>Shared helpers: fixture paths and canned clients.</summary>
internal static class TestConfig
{
    internal const string TestKey = "test-key-123";

    /// <summary>The fixture folder, resolved from the test assembly's output directory.</summary>
    internal static string DataDirectory => Path.Combine(AppContext.BaseDirectory, "Data");

    internal static string ReadFixture(string relativePath) =>
        File.ReadAllText(Path.Combine(DataDirectory, relativePath));

    internal static SerpApiOptions Options(Action<string>? jsonLogger = null) => new()
    {
        ApiKey = TestKey,
        BaseUri = new Uri("https://serpapi.test/"),
        Timeout = TimeSpan.FromSeconds(10),
        JsonLogger = jsonLogger,
    };

    internal static (SerpApiAPI Client, FakeHttpMessageHandler Handler) Create(HttpResponseMessage response, SerpApiOptions? options = null)
    {
        var handler = new FakeHttpMessageHandler(response);
        return (new SerpApiAPI(new HttpClient(handler), options ?? Options()), handler);
    }

    internal static SerpApiAPI CreateThrowing(Exception exception) =>
        new(new HttpClient(new FakeHttpMessageHandler(exception)), Options());

    internal static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
}
