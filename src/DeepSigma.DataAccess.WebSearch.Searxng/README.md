# DeepSigma.DataAccess.WebSearch.Searxng

[![NuGet](https://img.shields.io/nuget/v/DeepSigma.DataAccess.WebSearch.Searxng.svg)](https://www.nuget.org/packages/DeepSigma.DataAccess.WebSearch.Searxng)
[![.NET](https://img.shields.io/badge/.NET-11.0-512BD4)](https://dotnet.microsoft.com)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/blob/main/LICENSE)

A typed .NET client for [SearXNG](https://docs.searxng.org/dev/search_api.html), the self-hostable, privacy-respecting
metasearch engine. It also includes an `IWebSearchProvider` adapter, so SearXNG can be swapped with other DeepSigma
search providers (Brave, SerpApi, ...) or combined with them.

Built on `DeepSigma.DataAccess.Web` (retries 429/503 honoring `Retry-After`) with source-generated `System.Text.Json`.

> Formerly `DeepSigma.DataAccess.WebSearch.UrlRetriever`. See [Migrating from UrlRetriever](#migrating-from-urlretriever).

---

## Table of Contents

- [Getting Started](#getting-started)
- [Two ways to use it](#two-ways-to-use-it)
- [Configuration](#configuration)
- [Search options](#search-options)
- [Responses](#responses)
- [Errors](#errors)
- [Testing](#testing)
- [Migrating from UrlRetriever](#migrating-from-urlretriever)
- [License](#license)

---

## Getting Started

### Prerequisites

| Component | Version |
|---|---|
| .NET | 11.0+ |
| SearXNG instance | Any version with `format=json` enabled |

> **You need a SearXNG instance with JSON output enabled.** The official Docker image ships with only HTML enabled,
> and every API call then fails with HTTP 403. The quickest way to get a working instance is the compose file in this
> repo: clone [the repo](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo) and run
> `docker compose up -d` from its root. That starts SearXNG at `http://localhost:8080` with JSON and the Bing engine
> enabled. Public instances usually have JSON disabled; for anything beyond a quick test, run your own.

Want to see it running first? The [demo app](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/tree/main/src/DeepSigma.DataAccess.WebSearch.DemoApp)
has a search-only mode: `dotnet run -- search "open source"`.

### Installation

```shell
dotnet add package DeepSigma.DataAccess.WebSearch.Searxng
```

### Quick Start

A complete console app (`Program.cs`) that searches a local SearXNG instance:

```csharp
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Searxng;

var client = new SearxngClient(new SearxngOptions
{
    BaseUri   = new Uri("http://localhost:8080"),
    UserAgent = "MyApp/1.0",
});

try
{
    SearxngResponse response = await client.SearchAsync("open source", new WebSearchOptions { Language = "en" });

    foreach (var result in response.Results)
        Console.WriteLine($"[{result.Engine}] {result.Title} — {result.Url}");

    foreach (var warning in response.Warnings)
        Console.WriteLine($"warning: {warning.Message}");
}
catch (ProviderConfigurationException ex)
{
    Console.WriteLine(ex.Message);   // e.g. JSON output disabled on the instance
}
catch (WebSearchException ex)
{
    Console.WriteLine($"Search failed ({ex.GetType().Name}): {ex.Message}");
}
```

Run it with `dotnet run`; you should see around 10 results. If the list is empty, the instance's upstream engines are
probably blocking requests (the `warning:` lines say which); see [Troubleshooting](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo#troubleshooting).

---

## Two ways to use it

| Type | Returns | Use when |
|---|---|---|
| `SearxngClient` | `SearxngResponse`: results plus answers, corrections, suggestions, metadata and unresponsive-engine warnings | You want everything SearXNG returns |
| `SearxngSearchProvider` (`IWebSearchProvider`) | `IReadOnlyList<SearchHit>` in the shared, provider-neutral shape | You want SearXNG to be swappable with Brave/SerpApi, or to use it with `WebSearchClient`, `FallbackSearchProvider` or `MergedSearchProvider` |

```csharp
IWebSearchProvider search = new SearxngSearchProvider(new SearxngOptions { BaseUri = new Uri("http://localhost:8080") });
IReadOnlyList<SearchHit> hits = await search.SearchAsync("open source");
// hits[0].Provider == "searxng", hits[0].Engine == "bing", hits[0].Rank == 1, hits[0].Score == SearXNG's score
```

### Dependency injection

```csharp
builder.Services.AddSearxng(options => builder.Configuration.GetSection("SearXNG").Bind(options));
```

This registers:

- `SearxngClient` as a typed `HttpClient` with a retry policy for HTTP 429/503 (honoring `Retry-After`, 3 attempts);
- `SearxngSearchProvider` as an `IWebSearchProvider` under the service key `"searxng"`, and as the default
  `IWebSearchProvider` if none is registered yet.

Options are validated at startup in hosted apps (`ValidateOnStart`), otherwise on first use.

---

## Configuration

### `SearxngOptions`

| Property | Type | Default | Rules |
|---|---|---|---|
| `BaseUri` | `Uri?` | — | **Required.** Absolute URI of the instance, e.g. `http://localhost:8080`. |
| `Timeout` | `TimeSpan` | `00:00:10` | Per-request timeout; greater than zero and at most 5 minutes. |
| `SearchPath` | `string` | `/search` | Must start with `/`. |
| `UserAgent` | `string?` | `null` | Sent as the `User-Agent` header. Recommended. |

Invalid values throw as soon as they are set (or bound from configuration), so a bad setting fails at startup rather
than on the first search.

```json
{
  "SearXNG": {
    "BaseUri": "http://localhost:8080",
    "Timeout": "00:00:10",
    "UserAgent": "MyApp/1.0"
  }
}
```

---

## Search options

Pass a `WebSearchOptions` (shared by all providers) or a `SearxngSearchOptions` (adds SearXNG-only settings).

| Option | SearXNG parameter | Notes |
|---|---|---|
| `Page` | `pageno` | Sent only for pages after the first. |
| `Language` (+ `Country`) | `language` | `en`, or `en-US` when both are set. A country without a language is ignored. |
| `SafeSearch` | `safesearch` | `Off`→0, `Moderate`→1, `Strict`→2. |
| `TimeRange` | `time_range` | `day`, `week`, `month`, `year`. |
| `ResultsPerPage` | — | **Not supported**: SearXNG's page size is fixed by the instance. Ignored. |
| `SearxngSearchOptions.Categories` | `categories` | e.g. `["general", "news"]`. |
| `SearxngSearchOptions.Engines` | `engines` | e.g. `["bing", "duckduckgo"]`. Only engines enabled on the instance work. |

```csharp
var options = new SearxngSearchOptions
{
    Language = "en",
    Country = "us",
    TimeRange = TimeRange.Week,
    Engines = ["bing"],
};
SearxngResponse response = await client.SearchAsync("dotnet 11", options);
```

---

## Responses

### `SearxngResponse`

| Property | Type | Description |
|---|---|---|
| `Results` | `IReadOnlyList<SearxngResult>` | Results in SearXNG's order. Results without a URL are dropped. |
| `Metadata` | `SearxngMetadata` | `InstanceBaseUrl`, `Query`, `Page`, `Duration`, `Partial`, `ResultCount`, `TotalResults`. |
| `Warnings` | `IReadOnlyList<SearxngWarning>` | One per unresponsive engine (`Engine`, `ErrorCode`, `Message`), e.g. `duckduckgo: CAPTCHA`. `Metadata.Partial` is `true` when there are any. |
| `Answers` | `IReadOnlyList<string>` | Instant answers, when any. |
| `Corrections` | `IReadOnlyList<string>` | Spelling corrections. |
| `Suggestions` | `IReadOnlyList<string>` | Related queries. |

### `SearxngResult`

`Title`, `Url`, `Snippet`, `Engine`, `Engines`, `Score`, `Category`, `PublishedDate`, `PrettyUrl`, `Template`,
`Thumbnail`, `ImageUrl`, `Author`, `IframeSrc`. `SearxngSearchProvider` maps these onto `SearchHit`
(`PrettyUrl`→`DisplayUrl`, `Thumbnail`→`ThumbnailUrl`, `IframeSrc`→`EmbedUrl`, `Template`→`AdditionalData["template"]`).

---

## Errors

Failures use the shared `WebSearchException` family from `DeepSigma.DataAccess.WebSearch.Abstraction`, with
`Provider == "searxng"`:

| Condition | Exception |
|---|---|
| Network failure or timeout, HTTP 5xx | `ProviderUnavailableException` |
| HTTP 403 (JSON output disabled), HTTP 404 (wrong `BaseUri`/`SearchPath`) | `ProviderConfigurationException` |
| HTTP 401 (instance behind an authenticating proxy) | `AuthenticationFailedException` |
| HTTP 429 (SearXNG's limiter), with `RetryAfter` | `RateLimitedException` |
| Other HTTP 4xx | `InvalidSearchRequestException` |
| Malformed or empty JSON | `ProviderResponseException` |
| Blank query | `ArgumentException` |

A search that succeeds with **no results** is not an error: check `Warnings` to see which engines failed.

---

## Testing

Unit tests run in-process with a fake `HttpMessageHandler`; no SearXNG instance is needed. From the repo root:

```shell
dotnet test --project test/DeepSigma.DataAccess.WebSearch.Searxng.Tests --filter-not-trait "Category=Live"
```

The live test needs SearXNG at `http://localhost:8080` (`docker compose up -d` from the repo root) and skips when none
is reachable:

```shell
dotnet test --project test/DeepSigma.DataAccess.WebSearch.Searxng.Tests --filter-trait "Category=Live"
```

---

## Migrating from UrlRetriever

| UrlRetriever (3.x) | Searxng |
|---|---|
| Package/namespace `DeepSigma.DataAccess.WebSearch.UrlRetriever` (+ `.Models`, `.Exceptions`) | `DeepSigma.DataAccess.WebSearch.Searxng` (one namespace) |
| `services.AddSearxngClient(...)` | `services.AddSearxng(...)` |
| `IUrlRetriever<SearchRequestOptions>` | `IWebSearchProvider` (`SearxngSearchProvider`) |
| `SearxngClient.SearchAsync` → `List<ResponseUrlRetrival>` | `SearxngSearchProvider.SearchAsync` → `IReadOnlyList<SearchHit>` |
| `SearxngClient.SearchRawAsync` → `SearchResponse` | `SearxngClient.SearchAsync` → `SearxngResponse` |
| `SearchRequestOptions(Page, Language, TimeRange: "week", SafeSearch: SafeSearchLevel.Strict, ...)` | `SearxngSearchOptions { Page, Language, TimeRange = TimeRange.Week, SafeSearch = SafeSearch.Strict, ... }` |
| `SearchResult`, `SearchMetadata`, `SearchWarning` | `SearxngResult`, `SearxngMetadata`, `SearxngWarning` |
| `SearxngUnsupportedFormatException` | `ProviderConfigurationException` |
| `SearxngUnavailableException`, `SearxngTimeoutException` | `ProviderUnavailableException` |
| `SearxngBadRequestException` | `InvalidSearchRequestException` (429 → `RateLimitedException`, 401 → `AuthenticationFailedException`) |
| `SearxngParseException` | `ProviderResponseException` |
| Polly standard resilience handler | `DeepSigma.DataAccess.Web` retry policy (429/503, honors `Retry-After`) |

---

## License

MIT. See the [LICENSE](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/blob/main/LICENSE) file.
