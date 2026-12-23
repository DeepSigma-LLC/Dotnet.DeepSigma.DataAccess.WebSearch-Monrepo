using System.Net;
using System.Text;
using System.Text.Json;

namespace DeepSigma.DataAccess.WebSearch.Tavily.Tests;

/// <summary>Shared helpers: fixture paths and canned clients.</summary>
internal static class TestConfig
{
    internal const string TestKey = "tvly-test-key-123";

    /// <summary>The fixture folder, resolved from the test assembly's output directory.</summary>
    internal static string DataDirectory => Path.Combine(AppContext.BaseDirectory, "Data");

    internal static string ReadFixture(string relativePath) =>
        File.ReadAllText(Path.Combine(DataDirectory, relativePath));

    internal static TavilyOptions Options(Action<string>? jsonLogger = null) => new()
    {
        ApiKey = TestKey,
        BaseUri = new Uri("https://tavily.test/"),
        Timeout = TimeSpan.FromSeconds(10),
        JsonLogger = jsonLogger,
    };

    internal static (TavilyAPI Client, FakeHttpMessageHandler Handler) Create(HttpResponseMessage response, TavilyOptions? options = null)
    {
        var handler = new FakeHttpMessageHandler(response);
        return (new TavilyAPI(new HttpClient(handler), options ?? Options()), handler);
    }

    internal static TavilyAPI CreateThrowing(Exception exception) =>
        new(new HttpClient(new FakeHttpMessageHandler(exception)), Options());

    internal static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    /// <summary>Parses a recorded request body.</summary>
    internal static JsonElement Body(string? json)
    {
        using var document = JsonDocument.Parse(json!);
        return document.RootElement.Clone();
    }
}
