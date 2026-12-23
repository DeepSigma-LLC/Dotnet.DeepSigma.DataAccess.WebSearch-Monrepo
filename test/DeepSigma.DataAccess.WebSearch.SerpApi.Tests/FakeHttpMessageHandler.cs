namespace DeepSigma.DataAccess.WebSearch.SerpApi.Tests;

/// <summary>Returns a canned response (or throws) and records the requests it received.</summary>
internal sealed class FakeHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> _respond;

    public FakeHttpMessageHandler(HttpResponseMessage response) => _respond = _ => response;
    public FakeHttpMessageHandler(Exception exception) => _respond = _ => throw exception;
    public FakeHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) => _respond = respond;

    public List<HttpRequestMessage> Requests { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        return Task.FromResult(_respond(request));
    }
}
