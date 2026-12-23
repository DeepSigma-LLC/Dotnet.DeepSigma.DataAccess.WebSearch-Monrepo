namespace DeepSigma.DataAccess.WebSearch.Brave.Tests;

/// <summary>Returns a canned response (or throws) and records the requests it received.</summary>
internal sealed class FakeHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> _respond;

    public FakeHttpMessageHandler(HttpResponseMessage response) => _respond = _ => response;
    public FakeHttpMessageHandler(Exception exception) => _respond = _ => throw exception;
    public FakeHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) => _respond = respond;

    public List<HttpRequestMessage> Requests { get; } = [];

    /// <summary>The headers of each request, captured before the request is disposed.</summary>
    public List<Dictionary<string, string>> RequestHeaders { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        RequestHeaders.Add(request.Headers.ToDictionary(h => h.Key, h => string.Join(",", h.Value), StringComparer.OrdinalIgnoreCase));
        return Task.FromResult(_respond(request));
    }
}
