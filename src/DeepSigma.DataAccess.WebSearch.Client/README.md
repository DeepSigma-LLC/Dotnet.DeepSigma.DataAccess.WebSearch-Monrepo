# DeepSigma.DataAccess.WebSearch.Client

A .NET orchestrator that turns a search query into structured page content. Given a query, it retrieves result URLs from a search backend (e.g. [SearXNG](https://docs.searxng.org/)), fetches each page's HTML in parallel, and extracts structured content (title, byline, language, published date, main text).

This package is the glue layer. The actual URL retrieval, HTML fetching, and content extraction are provided by three sibling NuGet packages — swap any of them for a different implementation of the same interface without touching this code.

[![.NET](https://img.shields.io/badge/.NET-11.0-512BD4)](https://dotnet.microsoft.com)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/blob/main/LICENSE)

---

## Table of Contents

- [Getting Started](#getting-started)
  - [Prerequisites](#prerequisites)
  - [Installation](#installation)
  - [Quick Start](#quick-start)
- [How It Fits Together](#how-it-fits-together)
- [API Reference](#api-reference)
- [Error Handling](#error-handling)
- [Running SearXNG Locally](#running-searxng-locally)
- [License](#license)

---

## Getting Started

### Prerequisites

- **.NET 11 SDK**
- **A SearXNG instance with JSON output enabled.** The quick start uses the default `UrlRetriever` implementation, which queries SearXNG. If you don't have one, clone the repo and run `docker compose up -d` from its root — see [Running SearXNG Locally](#running-searxng-locally).

Just want to see it work? The [demo app](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/tree/main/src/DeepSigma.DataAccess.WebSearch.DemoApp) runs this whole pipeline from the command line.

### Installation

```shell
dotnet add package DeepSigma.DataAccess.WebSearch.Client
dotnet add package DeepSigma.DataAccess.WebSearch.UrlRetriever
dotnet add package DeepSigma.DataAccess.WebSearch.ContentExtraction
```

`Client` depends only on `Abstraction` (pulled in automatically). `UrlRetriever` and `ContentExtraction` are the default implementations used below — swap either for your own implementation of the same interfaces.

### Quick Start

A complete console app (`Program.cs`):

```csharp
using DeepSigma.DataAccess.WebSearch.Abstraction.Model;
using DeepSigma.DataAccess.WebSearch.Client;
using DeepSigma.DataAccess.WebSearch.ContentExtraction.Extensions;
using DeepSigma.DataAccess.WebSearch.UrlRetriever;
using DeepSigma.DataAccess.WebSearch.UrlRetriever.Models;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();

// WebSearchClient logs through ILogger. Add a provider (e.g. AddConsole() from the
// Microsoft.Extensions.Logging.Console package) to see the log output.
services.AddLogging();

// 1. URL retriever: SearXNG (from the UrlRetriever package).
services.AddSearxngClient(new SearxngOptions
{
    BaseUri   = new Uri("http://localhost:8080"),
    Timeout   = TimeSpan.FromSeconds(10),
    UserAgent = "MyApp/1.0"
});

// 2. HTML fetcher + content extractor (from the ContentExtraction package).
services.AddWebPageDataExtraction();

// 3. The orchestrator.
services.AddWebSearchClient<SearchRequestOptions>();

await using var provider = services.BuildServiceProvider();
var client = provider.GetRequiredService<WebSearchClient<SearchRequestOptions>>();

// All options are optional; omitted values fall back to the SearXNG instance defaults.
var searchOptions = new SearchRequestOptions(Language: "en");

List<ResponseExtractedContent>? results =
    await client.SearchAndExtract("climate change research", searchOptions);

if (results is null)
{
    Console.WriteLine("The search step failed — is SearXNG running at http://localhost:8080?");
    return;
}

foreach (var r in results)
{
    if (r.Error)
    {
        Console.WriteLine($"[failed] {r.SourceUrlRetrival.Url}: {string.Join("; ", r.ErrorMessage ?? [])}");
        continue;
    }

    Console.WriteLine($"{r.Title} — {r.SourceUrlRetrival.Url}");
    Console.WriteLine(r.MainText[..Math.Min(r.MainText.Length, 300)]);
    Console.WriteLine();
}
```

Run it with `dotnet run`. You should see a title, URL and the start of the extracted text for each result (typically about 10). If you get no results, see [Troubleshooting](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo#troubleshooting).

---

## How It Fits Together

This package ships a single public class, `WebSearchClient<TSearchOptions>`, that orchestrates three external dependencies:

| Dependency | Package | Responsibility |
|---|---|---|
| `IUrlRetriever<TSearchOptions>` | `DeepSigma.DataAccess.WebSearch.UrlRetriever` | Sends the query to a search backend and returns result URLs |
| `IHtmlRetriever` | `DeepSigma.DataAccess.WebSearch.ContentExtraction` | Fetches raw HTML for a given URL |
| `IContentExtractor` | `DeepSigma.DataAccess.WebSearch.ContentExtraction` | Parses HTML and extracts structured content |

Interfaces and domain models (`ResponseUrlRetrival`, `ResponseHtmlContent`, `ResponseExtractedContent`) live in `DeepSigma.DataAccess.WebSearch.Abstraction`.

```mermaid
flowchart LR
    App["Your App"]
    WSC["WebSearchClient&lt;TSearchOptions&gt;"]
    UR["IUrlRetriever"]
    HR["IHtmlRetriever"]
    CE["IContentExtractor"]
    Backend["Search Backend<br/>(e.g. SearXNG)"]
    Web["Target Web Pages"]

    App -->|"SearchAndExtract(query, options)"| WSC
    WSC -->|"1. Get result URLs"| UR
    UR -->|"HTTP / JSON"| Backend
    WSC -->|"2. Fetch HTML (parallel, throttled)"| HR
    HR -->|"HTTP GET"| Web
    WSC -->|"3. Extract structured content"| CE
```

**Data flow:**

1. Caller invokes `SearchAndExtract(query, options, maxConcurrency, ct)` on `WebSearchClient`.
2. `IUrlRetriever` queries the search backend and returns a list of URLs.
3. Each URL is fetched via `IHtmlRetriever` in parallel, throttled by a `SemaphoreSlim` (default: 8 concurrent requests).
4. Each HTML document is parsed by `IContentExtractor` into a `ResponseExtractedContent`.
5. Results are aggregated and returned; per-URL failures produce a `ResponseExtractedContent` with `Error = true`.

---

## API Reference

### `WebSearchClient<TSearchOptions>`

Generic orchestrator. `TSearchOptions` is the options type understood by the registered `IUrlRetriever<TSearchOptions>` — for the SearXNG retriever it is `SearchRequestOptions`.

**Constructor** (resolved via DI):

```csharp
WebSearchClient(
    IUrlRetriever<TSearchOptions> urlRetriever,
    IHtmlRetriever                htmlRetriever,
    IContentExtractor             contentExtractor,
    ILogger<WebSearchClient<TSearchOptions>> logger)
```

**Method:**

```csharp
Task<List<ResponseExtractedContent>?> SearchAndExtract(
    string            query,
    TSearchOptions    searchOptions,
    int               maxConcurrency    = 8,
    CancellationToken cancellationToken = default)
```

| Parameter | Description |
|---|---|
| `query` | The search query string. |
| `searchOptions` | Backend-specific options (engines, language, time range, etc.). |
| `maxConcurrency` | Maximum number of URLs fetched and extracted concurrently. Defaults to 8. |
| `cancellationToken` | Cancels the whole pipeline. On cancellation, `OperationCanceledException` is rethrown. |

**Return value:**

- `List<ResponseExtractedContent>` — one entry per URL that was processed. URLs whose HTML fetch or extraction threw return an entry with `Error = true` and the exception message in `ErrorMessage`.
- `null` — the URL-retrieval step itself failed (e.g. the search backend was unreachable). Details are logged.

### `ResponseExtractedContent`

Fields populated on a successful extraction (from the `Abstraction` package):

| Field | Description |
|---|---|
| `Title` | Page title. |
| `Byline` | Author or byline, when available. |
| `Language` | Detected language of the page. |
| `PublishedAt` | Published or last-modified date, when available. |
| `MainText` | Primary textual content of the page. |
| `Error` | `true` when extraction failed for this URL. |
| `ErrorMessage` | List of error messages when `Error` is `true`. |

---

## Error Handling

`WebSearchClient` is intentionally tolerant — a single bad URL should not abort the whole batch.

| Failure | Behavior |
|---|---|
| `IUrlRetriever` throws (backend unreachable, bad response, etc.) | The exception is logged and `SearchAndExtract` returns `null`. |
| `IHtmlRetriever` or `IContentExtractor` throws for a single URL | The exception is logged and a `ResponseExtractedContent` with `Error = true` and the message in `ErrorMessage` is included in the result list. |
| `OperationCanceledException` at any stage | Logged as a warning and rethrown to the caller. |

Exception types and HTTP-level error classification are the responsibility of the underlying `UrlRetriever` and `ContentExtraction` packages — see their READMEs.

---

## Running SearXNG Locally

The default SearXNG Docker image ships with JSON format **disabled**, which causes HTTP 403 on API requests. The repo root contains a shared [`docker-compose.yml`](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/blob/main/docker-compose.yml) and [`searxng/settings.yml`](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/blob/main/searxng/settings.yml) that start a correctly configured instance. From the repo root:

```shell
docker compose up -d
```

This exposes SearXNG at `http://localhost:8080` with `json` added to `search.formats` and the Bing engine enabled, matching the `BaseUri` in the quick-start example. Public engines sometimes block automated traffic (CAPTCHAs, rate limits); if searches start returning nothing, see [Troubleshooting](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo#troubleshooting).

### SearXNG Running in Docker

![SearXNG Running in Docker](https://raw.githubusercontent.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/main/docs/images/SearXNG-Running-In-Docker.png)

### SearXNG Browser Instance

![SearXNG Browser Instance](https://raw.githubusercontent.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/main/docs/images/SearXNG-Browser-Instance.png)

---

## License

MIT — see [LICENSE](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/blob/main/LICENSE).

---

*Built by [DeepSigma LLC](https://github.com/DeepSigma-LLC)*
