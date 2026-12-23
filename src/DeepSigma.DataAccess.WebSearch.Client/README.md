# DeepSigma.DataAccess.WebSearch.Client

[![NuGet](https://img.shields.io/nuget/v/DeepSigma.DataAccess.WebSearch.Client)](https://www.nuget.org/packages/DeepSigma.DataAccess.WebSearch.Client)
[![.NET](https://img.shields.io/badge/.NET-11.0-512BD4)](https://dotnet.microsoft.com)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/blob/main/LICENSE)

Turns a search query into extracted page content. `WebSearchClient` searches any `IWebSearchProvider`, fetches every
hit's page in parallel, and extracts title, byline, language, publish date and main text. The package also lets you
combine providers: `FallbackSearchProvider` (try Brave, then SearXNG when Brave fails) and `MergedSearchProvider`
(search several at once and merge the results).

---

## Table of Contents

- [Getting Started](#getting-started)
- [How it fits together](#how-it-fits-together)
- [Results: `PageResult`](#results-pageresult)
- [Combining providers](#combining-providers)
- [Dependency injection](#dependency-injection)
- [API reference](#api-reference)
- [Error handling](#error-handling)
- [Running SearXNG locally](#running-searxng-locally)
- [License](#license)

---

## Getting Started

### Prerequisites

- **.NET 11 SDK**
- **A search provider.** The quick start uses SearXNG, which needs a running instance with JSON output enabled. If you
  don't have one, clone the repo and run `docker compose up -d` from its root; see [Running SearXNG locally](#running-searxng-locally).

Just want to see it work? The [demo app](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/tree/main/src/DeepSigma.DataAccess.WebSearch.DemoApp)
runs this whole pipeline from the command line.

### Installation

```shell
dotnet add package DeepSigma.DataAccess.WebSearch.Client
dotnet add package DeepSigma.DataAccess.WebSearch.Searxng
dotnet add package DeepSigma.DataAccess.WebSearch.ContentExtraction
```

`Client` depends only on `Abstraction` (pulled in automatically). `Searxng` and `ContentExtraction` are the
implementations used below; any `IWebSearchProvider`, `IPageFetcher` and `IContentExtractor` work.

### Quick Start

A complete console app (`Program.cs`):

```csharp
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Client;
using DeepSigma.DataAccess.WebSearch.ContentExtraction.Extensions;
using DeepSigma.DataAccess.WebSearch.Searxng;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddLogging();   // add a provider (e.g. AddConsole() from Microsoft.Extensions.Logging.Console) to see logs

services.AddSearxng(o =>                       // 1. search provider: IWebSearchProvider "searxng"
{
    o.BaseUri = new Uri("http://localhost:8080");
    o.UserAgent = "MyApp/1.0";
});
services.AddWebPageDataExtraction();           // 2. IPageFetcher + IContentExtractor
services.AddWebSearchClient();                 // 3. WebSearchClient

await using var provider = services.BuildServiceProvider();
var client = provider.GetRequiredService<WebSearchClient>();

try
{
    WebSearchResponse response = await client.SearchAndExtractAsync(
        "climate change research", new WebSearchOptions { Language = "en" });

    foreach (PageResult result in response.Pages)
    {
        Console.WriteLine(result switch
        {
            ExtractedPage page => $"{page.Content.Title ?? page.Hit.Title} — {page.Hit.Url}\n{page.Content.MainText[..Math.Min(page.Content.MainText.Length, 300)]}\n",
            PageFailure failure => $"[failed] {failure.Hit.Url}: {failure.Error.Message}\n",
            null => "",
        });
    }
}
catch (WebSearchException ex)
{
    Console.WriteLine($"The search failed ({ex.GetType().Name}): {ex.Message}");
}
```

Run it with `dotnet run`. You should see a title, URL and the start of the extracted text for each result (typically
about 10). If you get no results, see [Troubleshooting](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo#troubleshooting).

---

## How it fits together

```mermaid
flowchart LR
    App["Your app"] -->|"SearchAndExtractAsync(query, options)"| WSC["WebSearchClient"]
    WSC -->|"1. search"| P["IWebSearchProvider<br/>(SearXNG, Brave, SerpApi,<br/>Fallback, Merged)"]
    WSC -->|"2. fetch (parallel, throttled)"| F["IPageFetcher"]
    WSC -->|"3. extract"| E["IContentExtractor"]
```

1. The provider returns `SearchHit`s in rank order.
2. Each hit's page is fetched, at most `maxConcurrency` (default 8) at a time.
3. Each page is extracted. A page that fails becomes a `PageFailure`; the others carry on.
4. You get a `WebSearchResponse` with the hits and one `PageResult` per hit, in rank order.

---

## Results: `PageResult`

`PageResult` is a C# union of two cases:

| Case | Contains |
|---|---|
| `ExtractedPage(SearchHit Hit, ExtractedContent Content)` | The hit and its extracted content. |
| `PageFailure(SearchHit Hit, Exception Error)` | The hit and what went wrong (e.g. a `WebPageFetchHttpException` for a 404). |

A `switch` over a `PageResult` must handle both cases; the compiler checks. `PageResult` also has `Hit` and
`Succeeded`, and `WebSearchResponse` has `Extracted` and `Failed` for filtering:

```csharp
foreach (ExtractedPage page in response.Extracted)
    Index(page.Hit.Url, page.Content.MainText);

foreach (PageFailure failure in response.Failed)
    logger.LogWarning(failure.Error, "Skipped {Url}", failure.Hit.Url);
```

Want results as they arrive? `SearchAndExtractStreamingAsync` yields each `PageResult` as soon as it's ready
(completion order; use `result.Hit.Rank` to restore rank order):

```csharp
await foreach (PageResult result in client.SearchAndExtractStreamingAsync("query"))
    Console.WriteLine($"{result.Hit.Rank}: {(result.Succeeded ? "ok" : "failed")}");
```

---

## Combining providers

Both combinations are themselves `IWebSearchProvider`s, so they plug into `WebSearchClient` (or anything else) unchanged.
Hits always keep the name of the provider that actually produced them.

### `FallbackSearchProvider`: first useful answer

Tries providers in order. Moves on when a provider fails with a recoverable error (unavailable, rate limited, quota,
auth, configuration, bad response) or returns no hits (`FallBackOnEmptyResults`, default `true`). An
`InvalidSearchRequestException` is **not** retried elsewhere: a bad query fails everywhere. If every provider fails,
the last error is rethrown.

```csharp
IWebSearchProvider search = new FallbackSearchProvider([brave, searxng]);
```

The decision is made by `FallbackSearchProvider.ShouldFallBack(WebSearchException)`, an exhaustive `switch` over the
closed error hierarchy.

### `MergedSearchProvider`: everything at once

Searches all providers concurrently and interleaves their hits by rank (each provider's #1, then each #2, ...),
removing duplicate URLs (differences in scheme, `www.`, trailing slash, fragment or case don't count). Hits get a new
`Rank` for their merged position. Failed providers are skipped as long as one succeeds.

```csharp
IWebSearchProvider search = new MergedSearchProvider([searxng, brave]);
```

---

## Dependency injection

Provider packages register themselves under a service key equal to their name (`AddSearxng()` → `"searxng"`) and as
the default `IWebSearchProvider` when none is set. These helpers choose the default:

| Method | Effect |
|---|---|
| `AddWebSearchClient()` | Registers `WebSearchClient` (uses the default provider, fetcher and extractor). |
| `UseWebSearchProvider("searxng")` | Makes the named provider the default, e.g. chosen from configuration. |
| `AddFallbackSearchProvider("brave", "searxng")` | A fallback chain becomes the default (also keyed `"fallback"`). |
| `AddMergedSearchProvider("brave", "searxng")` | A merged provider becomes the default (also keyed `"merged"`). |

```csharp
services.AddSearxng(o => o.BaseUri = new Uri("http://localhost:8080"));
services.UseWebSearchProvider(builder.Configuration["WebSearch:Provider"] ?? "searxng");
services.AddWebPageDataExtraction();
services.AddWebSearchClient();
```

---

## API reference

### `WebSearchClient(IWebSearchProvider, IPageFetcher, IContentExtractor, ILogger<WebSearchClient>? = null)`

| Member | Description |
|---|---|
| `Task<WebSearchResponse> SearchAndExtractAsync(string query, WebSearchOptions? options = null, int maxConcurrency = 8, CancellationToken ct = default)` | Search, then fetch and extract every hit. |
| `IAsyncEnumerable<PageResult> SearchAndExtractStreamingAsync(...)` | Same, yielding each result as it completes. |
| `Task<PageResult> ExtractAsync(SearchHit hit, CancellationToken ct = default)` | Fetch and extract one hit. |
| `IWebSearchProvider Provider` | The provider in use. |

### `WebSearchResponse(string Query, string Provider, IReadOnlyList<SearchHit> Hits, IReadOnlyList<PageResult> Pages)`

Plus `Extracted` (`IEnumerable<ExtractedPage>`) and `Failed` (`IEnumerable<PageFailure>`).

---

## Error handling

| Situation | Behavior |
|---|---|
| The search fails | The provider's `WebSearchException` propagates (`ProviderUnavailableException`, `RateLimitedException`, ...). |
| A page fails to fetch or extract | That hit becomes a `PageFailure`; the other pages continue. |
| Cancellation | `OperationCanceledException` propagates. |
| Blank query / `maxConcurrency` ≤ 0 | `ArgumentException` / `ArgumentOutOfRangeException`. |

---

## Running SearXNG locally

The default SearXNG Docker image ships with JSON format **disabled**, which causes HTTP 403 on API requests. The repo
root contains a shared [`docker-compose.yml`](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/blob/main/docker-compose.yml)
and [`searxng/settings.yml`](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/blob/main/searxng/settings.yml)
that start a correctly configured instance. From the repo root:

```shell
docker compose up -d
```

This exposes SearXNG at `http://localhost:8080` with JSON output and the Bing engine enabled, matching the quick start.
Public engines sometimes block automated traffic (CAPTCHAs, rate limits); if searches start returning nothing, see
[Troubleshooting](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo#troubleshooting).

![SearXNG Running in Docker](https://raw.githubusercontent.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/main/docs/images/SearXNG-Running-In-Docker.png)

![SearXNG Browser Instance](https://raw.githubusercontent.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/main/docs/images/SearXNG-Browser-Instance.png)

---

## License

MIT. See the [LICENSE](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/blob/main/LICENSE) file.
