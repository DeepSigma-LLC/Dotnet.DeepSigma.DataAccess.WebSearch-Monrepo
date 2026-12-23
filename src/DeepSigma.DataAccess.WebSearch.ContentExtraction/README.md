# DeepSigma.DataAccess.WebSearch.ContentExtraction

[![NuGet Version](https://img.shields.io/nuget/v/DeepSigma.DataAccess.WebSearch.ContentExtraction)](https://www.nuget.org/packages/DeepSigma.DataAccess.WebSearch.ContentExtraction)
[![NuGet Downloads](https://img.shields.io/nuget/dt/DeepSigma.DataAccess.WebSearch.ContentExtraction)](https://www.nuget.org/packages/DeepSigma.DataAccess.WebSearch.ContentExtraction)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/blob/main/LICENSE)

A .NET 11 library for fetching and extracting clean, structured content from web pages. It separates the concerns of **fetching** HTML (over HTTP or via a headless browser) from **extracting** the meaningful article content, and returns structured data ready for indexing, ranking, or downstream processing.

---

## Table of Contents

- [Features](#features)
- [Getting Started](#getting-started)
  - [Prerequisites](#prerequisites)
  - [Installation](#installation)
  - [Quick Start](#quick-start)
- [Usage](#usage)
  - [With ASP.NET Core / Generic Host (DI)](#with-aspnet-core--generic-host-di)
  - [Standalone (no DI)](#standalone-no-di)
  - [JavaScript-rendered pages (Playwright)](#javascript-rendered-pages-playwright)
  - [Fallback extractor (AngleSharp)](#fallback-extractor-anglesharp)
- [Configuration](#configuration)
- [Error handling](#error-handling)
- [Return types](#return-types)
  - [FetchedPage](#fetchedpage)
  - [ExtractedContent](#extractedcontent)
- [Playwright setup](#playwright-setup)
- [Architecture](#architecture)
- [Project Structure](#project-structure)
- [Dependencies](#dependencies)
- [Testing](#testing)
- [Contributing](#contributing)
- [License](#license)

---

## Features

- **`HttpWebPageFetcher`** — downloads HTML over HTTP with:
  - Automatic gzip / brotli / deflate decompression
  - Redirect following (up to 10 hops)
  - Per-request timeout (default 30 s)
  - Configurable response-size guard (default 10 MB)
  - Content-type validation (rejects non-HTML by default)
  - Exponential-backoff retry on transient failures only (timeouts, network errors, HTTP 408/429/500/502/503/504; default 3 attempts). Permanent errors such as 404 fail immediately with `WebPageFetchHttpException`, and timeouts surface as `WebPageFetchTimeoutException`, so callers can tell them apart from each other and from user-initiated cancellation
- **`PlaywrightWebPageFetcher`** — renders pages in headless Chromium and captures the post-JavaScript HTML; lazy browser initialisation with thread-safe setup
- **`SmartReaderContentExtractor`** — extracts article title, byline, excerpt, publication date, language, and clean plain text using [SmartReader](https://github.com/strumenta/SmartReader) (a .NET port of Mozilla Readability); automatically strips navigation, ads, footers, and sidebars
- **`AngleSharpContentExtractor`** — CSS-selector-based fallback extractor powered by [AngleSharp](https://anglesharp.github.io/); useful for non-article pages or when Readability returns no readable content
- Clean interfaces (`IPageFetcher`, `IContentExtractor`) from [`DeepSigma.DataAccess.WebSearch.Abstraction`](https://www.nuget.org/packages/DeepSigma.DataAccess.WebSearch.Abstraction) for easy substitution and testing
- Structured `FetchedPage` and `ExtractedContent` records — drop-in for ranking, search indexing, or storage pipelines
- First-class ASP.NET Core DI support via `AddWebPageDataExtraction()`

---

## Getting Started

### Prerequisites

| Requirement | Version |
|---|---|
| .NET | 11.0 or later |
| Playwright browsers *(optional)* | Chromium — only for `PlaywrightWebPageFetcher`; see [Playwright setup](#playwright-setup) |

No search engine or other service is needed: give it any URL and it fetches and extracts the page.
To find URLs from a search query, pair it with [`DeepSigma.DataAccess.WebSearch.Searxng`](https://www.nuget.org/packages/DeepSigma.DataAccess.WebSearch.Searxng),
or use [`DeepSigma.DataAccess.WebSearch.Client`](https://www.nuget.org/packages/DeepSigma.DataAccess.WebSearch.Client) for search → fetch → extract in one call.

Want to see it running first? The [demo app](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/tree/main/src/DeepSigma.DataAccess.WebSearch.DemoApp) has an extract-only mode: `dotnet run -- extract https://en.wikipedia.org/wiki/Web_scraping`.

### Installation

```shell
dotnet add package DeepSigma.DataAccess.WebSearch.ContentExtraction
```

### Quick Start

A complete console app (`Program.cs`); it runs as-is:

```csharp
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.ContentExtraction.Exceptions;
using DeepSigma.DataAccess.WebSearch.ContentExtraction.Extractors;
using DeepSigma.DataAccess.WebSearch.ContentExtraction.Fetchers;

// Create instances directly — no DI required
var fetcher   = HttpWebPageFetcher.Create(new WebPageFetcherOptions { UserAgent = "MyApp/1.0" });
var extractor = new SmartReaderContentExtractor();

try
{
    FetchedPage page         = await fetcher.FetchAsync("https://en.wikipedia.org/wiki/Web_scraping");
    ExtractedContent content = await extractor.ExtractAsync(page);

    Console.WriteLine($"Title:    {content.Title}");
    Console.WriteLine($"Language: {content.Language}");
    Console.WriteLine($"Length:   {content.MainText.Length} characters");
    Console.WriteLine(content.MainText[..Math.Min(content.MainText.Length, 500)]);
}
catch (WebPageFetchException ex)
{
    // HTTP errors (e.g. 404), network failures, timeouts, oversized and non-HTML responses all derive from WebPageFetchException.
    Console.WriteLine($"Could not fetch the page: {ex.Message}");
}
```

Run it with `dotnet run`. You should see the article title and the first 500 characters of clean text, with navigation, sidebars and footers removed.
If a page comes back with little or no text, it is probably rendered with JavaScript — switch to [`PlaywrightWebPageFetcher`](#javascript-rendered-pages-playwright).


---

## Usage

### With ASP.NET Core / Generic Host (DI)

Register all services in one call, then inject `IPageFetcher` and `IContentExtractor`
wherever you need them.

```csharp
// Program.cs
using DeepSigma.DataAccess.WebSearch.ContentExtraction.Extensions;

builder.Services.AddWebPageDataExtraction(options =>
{
    options.UserAgent            = "MyBot/1.0 (+https://mysite.example/bot)";
    options.Timeout              = TimeSpan.FromSeconds(60);
    options.MaxAttempts          = 3;
    options.MaxResponseSizeBytes = 5 * 1024 * 1024; // 5 MB
});
```

```csharp
// ArticleService.cs
using DeepSigma.DataAccess.WebSearch.Abstraction;

public class ArticleService(IPageFetcher fetcher, IContentExtractor extractor)
{
    public async Task<ExtractedContent> GetArticleAsync(Uri url, CancellationToken ct = default)
    {
        var page = await fetcher.FetchAsync(url, ct);
        return await extractor.ExtractAsync(page, ct);
    }
}
```

---

### Standalone (no DI)

```csharp
using DeepSigma.DataAccess.WebSearch.ContentExtraction.Fetchers;
using DeepSigma.DataAccess.WebSearch.ContentExtraction.Extractors;

var options = new WebPageFetcherOptions
{
    UserAgent   = "MyBot/1.0 (+https://mysite.example/bot)",
    Timeout     = TimeSpan.FromSeconds(45),
    MaxAttempts = 2
};

var fetcher   = HttpWebPageFetcher.Create(options);
var extractor = new SmartReaderContentExtractor();

var page    = await fetcher.FetchAsync("https://example.com/article");
var content = await extractor.ExtractAsync(page);

Console.WriteLine($"Title   : {content.Title}");
Console.WriteLine($"Byline  : {content.Byline}");
Console.WriteLine($"Language: {content.Language}");
Console.WriteLine($"Date    : {content.PublishedAt}");
Console.WriteLine();
Console.WriteLine(content.MainText);
```

---

### JavaScript-rendered pages (Playwright)

Use `PlaywrightWebPageFetcher` when the target page requires JavaScript to render its
content. See [Playwright setup](#playwright-setup) for the one-time browser installation step.

**With DI — call `AddPlaywrightFetcher` after `AddWebPageDataExtraction`:**

```csharp
// Program.cs
using DeepSigma.DataAccess.WebSearch.ContentExtraction.Extensions;

builder.Services.AddWebPageDataExtraction(options =>
{
    options.UserAgent = "MyBot/1.0 (+https://mysite.example/bot)";
});
builder.Services.AddPlaywrightFetcher();
```

**Without DI:**

```csharp
using DeepSigma.DataAccess.WebSearch.ContentExtraction.Fetchers;
using DeepSigma.DataAccess.WebSearch.ContentExtraction.Extractors;

await using var fetcher = new PlaywrightWebPageFetcher(new WebPageFetcherOptions
{
    UserAgent = "MyBot/1.0 (+https://mysite.example/bot)"
});
var extractor = new SmartReaderContentExtractor();

var page    = await fetcher.FetchAsync("https://example.com/spa-page");
var content = await extractor.ExtractAsync(page);
```

> `PlaywrightWebPageFetcher` implements `IAsyncDisposable`. Always dispose it (`await using`)
> to cleanly shut down the headless browser process.

---

### Fallback extractor (AngleSharp)

`AngleSharpContentExtractor` uses CSS selectors to gather paragraphs directly. It is a
good choice for non-article pages (product pages, landing pages, etc.) where the Mozilla
Readability algorithm returns no readable content.

```csharp
using DeepSigma.DataAccess.WebSearch.ContentExtraction.Fetchers;
using DeepSigma.DataAccess.WebSearch.ContentExtraction.Extractors;

var fetcher   = HttpWebPageFetcher.Create();
var extractor = new AngleSharpContentExtractor();

var page    = await fetcher.FetchAsync("https://example.com/product");
var content = await extractor.ExtractAsync(page);

Console.WriteLine(content.MainText);
```

**Tip:** combine both extractors — try `SmartReaderContentExtractor` first and fall back to
`AngleSharpContentExtractor` when `MainText` is empty:

```csharp
var page = await fetcher.FetchAsync(url, ct);

var smart   = await smartExtractor.ExtractAsync(page, ct);
var content = smart.HasText ? smart : await angleSharpExtractor.ExtractAsync(page, ct);
```

---

## Configuration

`WebPageFetcherOptions` controls the behaviour of `HttpWebPageFetcher`.

| Property | Type | Default | Description |
|---|---|---|---|
| `UserAgent` | `string` | `"DefaultUserAgent/1.0"` | Value of the `User-Agent` request header |
| `Timeout` | `TimeSpan` | `00:00:30` | Per-request timeout |
| `MaxAttempts` | `int` | `3` | Total number of attempts (first try + retries) for transient failures; uses exponential backoff with jitter. Permanent HTTP errors (e.g. 404) are never retried |
| `MaxResponseSizeBytes` | `long` | `10485760` (10 MB) | Requests exceeding this size throw `ResponseTooLargeException` |
| `AllowNonHtmlContent` | `bool` | `false` | When `false`, non-`text/html` responses throw `ContentTypeNotAllowedException` |

---

## Error handling

All fetch-related exceptions derive from `WebPageFetchException` (namespace
`DeepSigma.DataAccess.WebSearch.ContentExtraction.Exceptions`), making it easy to catch
fetch failures as a group or handle specific cases individually.

| Exception | When thrown |
|---|---|
| `WebPageFetchHttpException` | The server answered with a non-success status. Exposes `StatusCode` and `Attempts`. Permanent errors (404, 403, 410, 400, …) are thrown on the **first** attempt; transient ones (408, 429, 500, 502, 503, 504) are retried and thrown only when `MaxAttempts` is exhausted. |
| `WebPageFetchTimeoutException` | All retry attempts timed out (i.e. the per-request `Timeout` expired on every try). Wraps the original `TaskCanceledException`. Does **not** inherit from `OperationCanceledException`, so it is never confused with a user-initiated cancellation. |
| `WebPageFetchNetworkException` | No response could be obtained on any attempt (DNS failure, connection refused, TLS error). Wraps the final `HttpRequestException`. |
| `ResponseTooLargeException` | The response body exceeds `MaxResponseSizeBytes`. |
| `ContentTypeNotAllowedException` | The server returned a non-`text/html` content type and `AllowNonHtmlContent` is `false`. |

> A true user cancellation (via `CancellationToken`) still propagates as `OperationCanceledException`
> and is never caught or wrapped by the fetcher.

**Example — distinguishing missing pages, timeouts and cancellations:**

```csharp
using DeepSigma.DataAccess.WebSearch.ContentExtraction.Exceptions;

try
{
    var page = await fetcher.FetchAsync(url, cancellationToken);
    var content = await extractor.ExtractAsync(page, cancellationToken);
}
catch (WebPageFetchHttpException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
{
    // The page does not exist — not worth retrying later
    logger.LogInformation("Page not found: {Url}", ex.Url);
}
catch (WebPageFetchTimeoutException ex)
{
    // All retry attempts timed out — log and skip or enqueue for later
    logger.LogWarning(ex, "Timed out fetching {Url} after {Attempts} attempt(s)", ex.Url, ex.Attempts);
}
catch (OperationCanceledException)
{
    // User or host cancelled — rethrow so the caller knows
    throw;
}
catch (WebPageFetchException ex)
{
    // Other HTTP errors, network failures, ContentTypeNotAllowedException, ResponseTooLargeException, ...
    logger.LogWarning(ex, "Fetch failed for {Url}: {Message}", ex.Url, ex.Message);
}
```

---

## Return types

Both records come from [`DeepSigma.DataAccess.WebSearch.Abstraction`](https://www.nuget.org/packages/DeepSigma.DataAccess.WebSearch.Abstraction).

### `FetchedPage`

Returned by `IPageFetcher.FetchAsync`. Contains the raw fetch output.

| Property | Type | Description |
|---|---|---|
| `Url` | `Uri` | The URL that was requested |
| `Html` | `string` | Full HTML source of the page |
| `StatusCode` | `HttpStatusCode` | HTTP status of the final response |
| `FetchedAt` | `DateTimeOffset` | When the content was fetched (UTC) |
| `ContentType` | `string?` | The response media type (e.g. `"text/html"`) |
| `FinalUrl` | `Uri?` | Where the content was served from after redirects; `null` when not redirected |
| `EffectiveUrl` | `Uri` | `FinalUrl ?? Url` |

---

### `ExtractedContent`

Returned by `IContentExtractor.ExtractAsync`. Contains the structured, cleaned content.

| Property | Type | Description |
|---|---|---|
| `Page` | `FetchedPage` | The page the content was extracted from |
| `MainText` | `string` | Clean, plain-text body of the article (empty when not readable) |
| `HasText` | `bool` | `true` when `MainText` is non-empty |
| `Url` | `Uri` | The page's `EffectiveUrl` |
| `Title` | `string?` | Page or article title |
| `Excerpt` | `string?` | Short summary or meta description |
| `Byline` | `string?` | Author / byline (populated by `SmartReaderContentExtractor`) |
| `Language` | `string?` | Language tag (e.g. `"en"`, `"fr"`) |
| `PublishedAt` | `DateTimeOffset?` | Publication date parsed from page metadata; `null` if not found |

---

## Playwright setup

`PlaywrightWebPageFetcher` requires Chromium to be installed on the host machine before use.
Run the following command once from your application's project directory (after building it) — locally or as part of your CI/CD pipeline.

**Local / development machine:**

```shell
pwsh bin/Debug/net11.0/playwright.ps1 install chromium
```

**GitHub Actions:**

```yaml
- name: Install Playwright browsers
  run: pwsh bin/Release/net11.0/playwright.ps1 install chromium
```

**Docker:**

```dockerfile
RUN pwsh /app/playwright.ps1 install chromium --with-deps
```

See the [Playwright for .NET documentation](https://playwright.dev/dotnet/docs/intro) for
full platform-specific setup guidance.

---

## Architecture

The library is split into two independent concerns connected by a single intermediate model.

```
┌──────────────────────────────────┐
│            IPageFetcher          │
│                                  │
│  HttpWebPageFetcher              │  ← HTTP with retry (default)
│  PlaywrightWebPageFetcher        │  ← headless Chromium (JS pages)
└────────────────┬─────────────────┘
                 │ FetchedPage
                 │  (Url, Html, StatusCode, ContentType, FinalUrl)
                 ▼
┌──────────────────────────────────┐
│         IContentExtractor        │
│                                  │
│  SmartReaderContentExtractor     │  ← Mozilla Readability (primary)
│  AngleSharpContentExtractor      │  ← CSS selectors (fallback)
└────────────────┬─────────────────┘
                 │ ExtractedContent
                 │  (Page, MainText, Title, Excerpt, Byline, Language, PublishedAt)
                 ▼
          downstream use
    (indexing, ranking, storage)
```

The interfaces are intentionally thin so implementations can be swapped in tests or replaced
with custom fetchers and extractors without changing any downstream code.

---

## Project Structure

```
src/DeepSigma.DataAccess.WebSearch.ContentExtraction/
├── Exceptions/
│   └── WebPageFetchException.cs             # Base exception + timeout, size, content-type variants
├── Extractors/
│   ├── AngleSharpContentExtractor.cs        # AngleSharp-based fallback extractor
│   └── SmartReaderContentExtractor.cs       # Mozilla Readability extractor (recommended)
├── Extensions/
│   └── ServiceCollectionExtensions.cs       # DI registration helpers
├── Fetchers/
│   ├── HttpWebPageFetcher.cs                # HTTP-based page fetcher
│   ├── PlaywrightWebPageFetcher.cs          # Headless Chromium fetcher
│   └── WebPageFetcherOptions.cs             # Fetcher configuration
└── DeepSigma.DataAccess.WebSearch.ContentExtraction.csproj

test/DeepSigma.DataAccess.WebSearch.ContentExtraction.Tests/
├── Extractors/
│   ├── AngleSharpContentExtractorTests.cs
│   └── SmartReaderContentExtractorTests.cs
├── Fetchers/
│   └── HttpWebPageFetcherTests.cs
└── DeepSigma.DataAccess.WebSearch.ContentExtraction.Tests.csproj
```

---

## Dependencies

| Package | Purpose |
|---|---|
| [AngleSharp](https://www.nuget.org/packages/AngleSharp) | HTML parsing for the AngleSharp extractor |
| [SmartReader](https://www.nuget.org/packages/SmartReader) | Mozilla Readability port for article extraction |
| [Microsoft.Playwright](https://www.nuget.org/packages/Microsoft.Playwright) | Headless browser automation |
| [DeepSigma.DataAccess.WebSearch.Abstraction](https://www.nuget.org/packages/DeepSigma.DataAccess.WebSearch.Abstraction) | Shared interfaces (`IPageFetcher`, `IContentExtractor`) and models |
| [Microsoft.Extensions.DependencyInjection.Abstractions](https://www.nuget.org/packages/Microsoft.Extensions.DependencyInjection.Abstractions) | DI integration |
| [Microsoft.Extensions.Http](https://www.nuget.org/packages/Microsoft.Extensions.Http) | `IHttpClientFactory` / typed client support |

---

## Testing

The tests live in `test/DeepSigma.DataAccess.WebSearch.ContentExtraction.Tests` (xUnit v3). From the repo root:

```shell
dotnet test test/DeepSigma.DataAccess.WebSearch.ContentExtraction.Tests
```

Test classes cover:
- `HttpWebPageFetcherTests` — integration tests for the HTTP fetcher
- `AngleSharpContentExtractorTests` — unit tests for AngleSharp extraction
- `SmartReaderContentExtractorTests` — unit tests for SmartReader extraction

---

## License

This project is licensed under the [MIT License](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/blob/main/LICENSE).  

