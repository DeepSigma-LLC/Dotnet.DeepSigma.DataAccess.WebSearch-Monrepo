namespace DeepSigma.DataAccess.WebSearch.Tavily.Tests;

/// <summary>Returns a canned response (or throws) and records the requests, and their bodies, it received.</summary>
internal sealed class FakeHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> _respond;

    public FakeHttpMessageHandler(HttpResponseMessage response) => _respond = _ => response;
    public FakeHttpMessageHandler(Exception exception) => _respond = _ => throw exception;
    public FakeHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) => _respond = respond;

    public List<HttpRequestMessage> Requests { get; } = [];

    /// <summary>The body of each request, read when it was sent (the client disposes the content afterwards).</summary>
    public List<string?> Bodies { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        Bodies.Add(request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken));
        return _respond(request);
    }
}
