using System.Net;
using System.Text;

namespace DeepSigma.DataAccess.WebSearch.Serper.Tests;

/// <summary>Shared helpers: fixture paths and canned clients.</summary>
internal static class TestConfig
{
    internal const string TestKey = "test-key-123";

    /// <summary>The fixture folder, resolved from the test assembly's output directory.</summary>
    internal static string DataDirectory => Path.Combine(AppContext.BaseDirectory, "Data");

    internal static string ReadFixture(string relativePath) =>
        File.ReadAllText(Path.Combine(DataDirectory, relativePath));

    internal static SerperOptions Options(Action<string>? jsonLogger = null) => new()
    {
        ApiKey = TestKey,
        BaseUri = new Uri("https://serper.test/"),
        Timeout = TimeSpan.FromSeconds(10),
        JsonLogger = jsonLogger,
    };

    internal static (SerperAPI Client, RecordingHandler Handler) Create(HttpResponseMessage response, SerperOptions? options = null)
    {
        var handler = new RecordingHandler(_ => response);
        return (new SerperAPI(new HttpClient(handler), options ?? Options()), handler);
    }

    internal static (SerperAPI Client, RecordingHandler Handler) Create(Func<HttpRequestMessage, HttpResponseMessage> respond)
    {
        var handler = new RecordingHandler(respond);
        return (new SerperAPI(new HttpClient(handler), Options()), handler);
    }

    internal static SerperAPI CreateThrowing(Exception exception) =>
        new(new HttpClient(new FakeHttpMessageHandler(exception)), Options());

    internal static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
}

/// <summary>Records each request with its body read eagerly (the request is disposed after sending).</summary>
internal sealed class RecordingHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
{
    public List<(HttpRequestMessage Request, string? Body)> Requests { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        Requests.Add((request, body));
        return respond(request);
    }
}
