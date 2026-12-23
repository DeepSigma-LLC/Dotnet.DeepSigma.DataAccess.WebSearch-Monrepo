using System.Net;
using DeepSigma.DataAccess.WebSearch.Abstraction;

namespace DeepSigma.DataAccess.WebSearch.Client.Tests;

internal static class Hits
{
    public static SearchHit Make(string url, string provider = "fake", int? rank = null) =>
        new(url, $"Title of {url}", null, provider) { Rank = rank };

    public static IReadOnlyList<SearchHit> Many(string provider, params string[] urls) =>
        [.. urls.Select((u, i) => Make(u, provider, i + 1))];
}

/// <summary>A provider that returns fixed hits, or throws, and counts calls.</summary>
internal sealed class FakeProvider(string name, Func<IReadOnlyList<SearchHit>> answer) : IWebSearchProvider
{
    public FakeProvider(string name, params string[] urls) : this(name, () => Hits.Many(name, urls)) { }

    public static FakeProvider Failing(string name, WebSearchException error) => new(name, () => throw error);

    public int Calls { get; private set; }
    public WebSearchOptions? LastOptions { get; private set; }

    public string Name => name;

    public Task<IReadOnlyList<SearchHit>> SearchAsync(string query, WebSearchOptions? options = null, CancellationToken cancellationToken = default)
    {
        Calls++;
        LastOptions = options;
        return Task.FromResult(answer());
    }
}

/// <summary>Returns a page for every URL, except URLs listed in <c>failures</c>, which throw.</summary>
internal sealed class FakeFetcher(Dictionary<string, Exception>? failures = null, TimeSpan? delay = null) : IPageFetcher
{
    private int _current;

    public int MaxConcurrent { get; private set; }

    public async Task<FetchedPage> FetchAsync(Uri url, CancellationToken cancellationToken = default)
    {
        var now = Interlocked.Increment(ref _current);
        lock (this) MaxConcurrent = Math.Max(MaxConcurrent, now);
        try
        {
            if (delay is { } d)
                await Task.Delay(d, cancellationToken);

            if (failures is not null && failures.TryGetValue(url.ToString(), out var error))
                throw error;

            return new FetchedPage(url, $"<html><body><p>Body of {url}</p></body></html>", HttpStatusCode.OK, DateTimeOffset.UtcNow);
        }
        finally
        {
            Interlocked.Decrement(ref _current);
        }
    }
}

/// <summary>Extracts "Text of {url}" from any page.</summary>
internal sealed class FakeExtractor : IContentExtractor
{
    public Task<ExtractedContent> ExtractAsync(FetchedPage page, CancellationToken cancellationToken = default) =>
        Task.FromResult(new ExtractedContent(page, $"Text of {page.Url}") { Title = $"Extracted {page.Url}" });
}
