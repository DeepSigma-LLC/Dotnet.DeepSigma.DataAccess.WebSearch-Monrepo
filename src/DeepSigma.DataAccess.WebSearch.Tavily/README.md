# DeepSigma.DataAccess.WebSearch.Tavily

[![NuGet](https://img.shields.io/nuget/v/DeepSigma.DataAccess.WebSearch.Tavily.svg)](https://www.nuget.org/packages/DeepSigma.DataAccess.WebSearch.Tavily)
[![.NET](https://img.shields.io/badge/.NET-11.0-512BD4)](https://dotnet.microsoft.com)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/blob/main/LICENSE)

A typed .NET client for the [Tavily API](https://tavily.com), the search API built for AI agents and RAG. It covers
Search (relevance-scored results, optional LLM answers and full page content), Extract, Crawl, Map and Usage. It
also includes an `IWebSearchProvider` adapter, so Tavily can be swapped with other DeepSigma search providers
(SearXNG, Brave, SerpApi, ...) or combined with them.

Built on `DeepSigma.DataAccess.Web` (retries 429/503 honoring `Retry-After`) with source-generated `System.Text.Json`.

---

## Table of Contents

- [Getting Started](#getting-started)
- [Two ways to use it](#two-ways-to-use-it)
- [API reference](#api-reference)
- [Configuration](#configuration)
- [Search options](#search-options)
- [Errors](#errors)
- [Testing](#testing)
- [License](#license)

---

## Getting Started

### Prerequisites

| Component | Notes |
|---|---|
| .NET | 11.0+ |
| Tavily API key | Sign up at [app.tavily.com](https://app.tavily.com) and copy the key (it starts with `tvly-`) from the dashboard |

> **Tavily bills in credits.** The free Researcher plan includes 1,000 credits a month; paid plans and
> pay-as-you-go add more (see [pricing](https://docs.tavily.com/documentation/api-credits)). A basic, fast or
> ultra-fast search costs 1 credit and an advanced search 2. Extract costs 1 credit per 5 successful URLs (2 at
> advanced depth), Map 1 credit per 10 pages (2 with instructions), and Crawl the Map cost plus the Extract cost.
> Failed URLs and failed Map requests are not charged; Usage is free. Rate limits are 100 requests a minute on the
> free plan and 1,000+ on paid plans; Crawl and Map are limited to 100 a minute and Usage to 10 per 10 minutes.

Keep the key out of source code. The samples read it from the `TAVILY_API_KEY` environment variable:

```powershell
$env:TAVILY_API_KEY = "tvly-your-key"
```

### Installation

```shell
dotnet add package DeepSigma.DataAccess.WebSearch.Tavily
```

### Quick Start

A complete console app (`Program.cs`) that checks your credits, then searches with an answer:

```csharp
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Tavily;

var apiKey = Environment.GetEnvironmentVariable("TAVILY_API_KEY");
if (string.IsNullOrWhiteSpace(apiKey))
{
    Console.WriteLine("Set the TAVILY_API_KEY environment variable first.");
    return;
}

var tavily = new TavilyAPI(apiKey);

try
{
    TavilyUsageResponse? usage = await tavily.Usage.GetUsage();   // free
    Console.WriteLine($"{usage?.Account?.CurrentPlan}: {usage?.Account?.PlanCreditsLeft} plan credits left");

    TavilySearchResponse? response = await tavily.Search.GetSearch(   // one credit
        new TavilySearchRequest("Who is Leo Messi?")
        {
            MaxResults = 5,
            IncludeAnswer = TavilyAnswerMode.Basic,
        });

    if (!string.IsNullOrEmpty(response?.Answer))
        Console.WriteLine($"Answer: {response.Answer}");

    foreach (var result in response?.Results ?? [])
        Console.WriteLine($"{result.Score:0.00}  {result.Title} — {result.Url}");
}
catch (AuthenticationFailedException)
{
    Console.WriteLine("Tavily rejected the API key. Check TAVILY_API_KEY.");
}
catch (QuotaExceededException)
{
    Console.WriteLine("The Tavily account or key is out of credits.");
}
catch (WebSearchException ex)
{
    Console.WriteLine($"Search failed ({ex.GetType().Name}): {ex.Message}");
}
```

Run it with `dotnet run`; you should see your plan, a one-paragraph answer, then 5 results with their relevance
scores. If it fails, the [Errors](#errors) table says what each exception means; see also
[Troubleshooting](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo#troubleshooting).

---

## Two ways to use it

| Type | Returns | Use when |
|---|---|---|
| `TavilyAPI` | Typed Tavily responses: `TavilySearchResponse` (results with scores, answer, images, raw content), `TavilyExtractResponse`, `TavilyCrawlResponse`, `TavilyMapResponse`, `TavilyUsageResponse` | You want everything Tavily offers |
| `TavilySearchProvider` (`IWebSearchProvider`) | `IReadOnlyList<SearchHit>` in the shared, provider-neutral shape | You want Tavily to be swappable with SearXNG/Brave/SerpApi, or to use it with `WebSearchClient`, `FallbackSearchProvider` or `MergedSearchProvider` |

```csharp
IWebSearchProvider search = new TavilySearchProvider(apiKey);
IReadOnlyList<SearchHit> hits = await search.SearchAsync("open source", new WebSearchOptions { ResultsPerPage = 10 });
// hits[0].Provider == "tavily", hits[0].Rank == 1, hits[0].Score == Tavily's relevance score
```

Each `SearchHit` maps `url` → `Url`, `title` → `Title`, `content` → `Snippet`, position → `Rank`, `score` → `Score`,
`published_date` → `PublishedAt` (news topic, or with `include_published_date`), `favicon` → `ThumbnailUrl`, the first
result image → `ImageUrl`, and the topic (when set) → `Category`. `AdditionalData` holds `raw_content`,
`published_date` (raw), `favicon`, `images` and `id` when present; the first hit also carries the response's
`answer` and `request_id`.

### Dependency injection

```csharp
builder.Services.AddTavily(options =>
    options.ApiKey = builder.Configuration["TAVILY_API_KEY"]);
```

This registers:

- `TavilyAPI` as a typed `HttpClient` with a retry policy for HTTP 429/503 (honoring `Retry-After`, 3 attempts);
- `TavilySearchProvider` as an `IWebSearchProvider` under the service key `"tavily"`, and as the default
  `IWebSearchProvider` if none is registered yet.

Options are validated at startup in hosted apps (`ValidateOnStart`), otherwise on first use. A missing key fails
validation; it is never defaulted.

---

## API reference

Every endpoint has a `Get*` method that calls Tavily and a static `Get*FromJson` that parses a saved response
without a network call (useful for tests and replaying captures). Requests are JSON bodies; every request property
except the required one is optional, and `null` leaves the parameter out so Tavily applies its default. Values
outside Tavily's documented ranges throw `ArgumentOutOfRangeException` when set.

### `tavily.Search` (`POST /search`, 1 credit basic, 2 advanced)

| Method | Returns |
|---|---|
| `GetSearch(query)` | `TavilySearchResponse` with Tavily's defaults (basic depth, general topic, 10 results) |
| `GetSearch(TavilySearchRequest)` | `TavilySearchResponse` with every option |

`TavilySearchRequest` covers `SearchDepth` (`Basic`/`Advanced`/`Fast`/`UltraFast`), `Topic`
(`General`/`News`/`Finance`), `MaxResults` (0–20), `ChunksPerSource` (1–3), `TimeRange`, `StartDate`/`EndDate`,
`IncludeAnswer` (`Basic`/`Advanced`), `IncludeRawContent` (`Markdown`/`Text`), `IncludeImages`,
`IncludeImageDescriptions`, `IncludeFavicon`, `IncludeDomains` (≤300) / `ExcludeDomains` (≤150) /
`IncludeDomainsMode`, `Country` (Tavily country name), `Language`, `FilterByLanguage`, `SafeSearch`, `ExactMatch`,
`AutoParameters`, `MaxAgeHours`, `IncludePublishedDate`, `FilterByPublishedDate` and `IncludeUsage`.

```csharp
var news = await tavily.Search.GetSearch(new TavilySearchRequest("central bank rates")
{
    Topic = TavilyTopic.News,
    TimeRange = TimeRange.Week,
    IncludeDomains = ["reuters.com", "apnews.com"],
});
```

`Country` takes Tavily's lowercase English country names (`united states`, `south korea`, ...), not ISO codes.
`TavilyCountries.FromIsoCode("US")` and `TavilyCountries.Resolve("US" or "United States")` convert; the adapter does
this for you.

### `tavily.Extract` (`POST /extract`, 1 credit per 5 URLs)

`GetExtract(urls)` / `GetExtract(TavilyExtractRequest)` → `TavilyExtractResponse` for 1–20 URLs, with `Query` +
`ChunksPerSource` (reranked chunks), `ExtractDepth`, `Format`, `IncludeImages`, `IncludeFavicon`,
`IncludePublishedDate`, `Timeout` (1–60 s) and `IncludeUsage`. Extract answers HTTP 200 even when URLs fail: check
`FailedResults` as well as `Results`. Only a request where every URL is invalid throws.

```csharp
var pages = await tavily.Extract.GetExtract(["https://en.wikipedia.org/wiki/Lionel_Messi"]);
Console.WriteLine(pages?.Results.FirstOrDefault()?.RawContent);
```

> **Overlap with ContentExtraction.** Extract does what `IPageFetcher` + `IContentExtractor` from
> `DeepSigma.DataAccess.WebSearch.ContentExtraction` do locally (fetch a page, return its readable text), but
> server-side and billed per URL. This package does not implement those interfaces; use `tavily.Extract` directly
> when you want Tavily to do the fetching (it handles JavaScript-heavy and blocked pages without a local browser).

### `tavily.Crawl` (`POST /crawl`) and `tavily.Map` (`POST /map`)

`GetCrawl(TavilyCrawlRequest)` traverses a site from `Url` and returns each page's content;
`GetMap(TavilyMapRequest)` returns only the discovered URLs. Both take `Instructions`, `MaxDepth` (1–5), `MaxBreadth`
(1–500), `Limit`, `SelectPaths`/`SelectDomains`/`ExcludePaths`/`ExcludeDomains` (regular expressions),
`AllowExternal`, `Timeout` (10–150 s) and `IncludeUsage`; Crawl adds `ChunksPerSource`, `ExtractDepth`, `Format`,
`IncludeImages` and `IncludeFavicon`. A crawl can run up to 150 seconds by default, so raise `TavilyOptions.Timeout`
for large sites. An unsupported URL throws `InvalidSearchRequestException` (HTTP 403).

```csharp
var map = await tavily.Map.GetMap(new TavilyMapRequest("docs.tavily.com") { MaxDepth = 2, SelectPaths = ["/documentation/.*"] });
```

### `tavily.Usage` (`GET /usage`, free)

`GetUsage()` → `TavilyUsageResponse`: `Key` (`Usage`, `Limit` (`null` = unlimited), per-endpoint usage) and `Account`
(`CurrentPlan`, `PlanUsage`, `PlanLimit`, `PlanCreditsLeft`, `PaygoUsage`, `PaygoLimit`, per-endpoint usage).

Tavily's asynchronous Research endpoints are not wrapped yet.

---

## Configuration

### `TavilyOptions`

| Property | Default | Notes |
|---|---|---|
| `ApiKey` | none (required) | Sent as `Authorization: Bearer`. Blank values are rejected |
| `BaseUri` | `https://api.tavily.com/` | Must be absolute. Change only for testing or a proxy |
| `Timeout` | 60 s | Per request; greater than zero, at most 5 minutes |
| `ProjectId` | `null` | Sent as `X-Project-ID` to track usage per Tavily project |
| `JsonLogger` | `null` | Receives every raw response body (also failed ones) before parsing, e.g. to capture fixtures |

`new TavilyAPI(apiKey, options?)` builds its own `HttpClient` with the same 429/503 retry policy as the DI
registration; `new TavilyAPI(httpClient, options)` uses yours.

---

## Search options

Pass a plain `WebSearchOptions` to `TavilySearchProvider` for provider-neutral code, or a `TavilySearchOptions` for
Tavily extras.

| Shared option | Tavily parameter | Notes |
|---|---|---|
| `Page` | none | **Tavily has no paging.** Page 1 searches; any later page returns no hits without sending a request (no credit spent) |
| `ResultsPerPage` | `max_results` | Capped at 20 (Tavily's maximum) |
| `Language` | `language` | ISO 639-1, e.g. `en`. Tavily boosts the language rather than filtering by it |
| `Country` | `country` | ISO 3166-1 code (or name) converted to Tavily's country name, e.g. `us` → `united states`. Sent only for the general topic; unsupported countries are ignored |
| `SafeSearch` | `safe_search` | `Off` → `false`; `Moderate` and `Strict` → `true` (Tavily has one level). Ignored for `Fast`/`UltraFast` depth, which don't support it |
| `TimeRange` | `time_range` | `day` / `week` / `month` / `year` |

| `TavilySearchOptions` extra | Parameter | Notes |
|---|---|---|
| `SearchDepth` | `search_depth` | `Basic` (default, 1 credit), `Advanced` (2 credits), `Fast`, `UltraFast` |
| `Topic` | `topic` | `General` (default), `News` (adds published dates), `Finance`. Becomes the hits' `Category` |
| `IncludeAnswer` | `include_answer` | `Basic` or `Advanced`; the answer is on the first hit's `AdditionalData["answer"]` |
| `IncludeRawContent` | `include_raw_content` | `Markdown` or `Text`; on each hit's `AdditionalData["raw_content"]` |
| `ChunksPerSource` | `chunks_per_source` | 1–3 content chunks that make up the snippet |
| `IncludeDomains` / `ExcludeDomains` | `include_domains` / `exclude_domains` | Up to 300 / 150 domains |
| `IncludeImages` | `include_images` | The first result image becomes `ImageUrl` |
| `IncludeFavicon` | `include_favicon` | The favicon becomes `ThumbnailUrl` |
| `ExactMatch` | `exact_match` | Only results containing the query's quoted phrases |
| `StartDate` / `EndDate` | `start_date` / `end_date` | `yyyy-MM-dd` |

---

## Errors

Failures use the shared `WebSearchException` family from `DeepSigma.DataAccess.WebSearch.Abstraction`, with
`Provider == "tavily"`. Tavily answers errors with an HTTP status and `{"detail": {"error": "..."}}`; the status
decides the exception and the message is included:

| Condition | Exception |
|---|---|
| HTTP 401 (missing or invalid API key) | `AuthenticationFailedException` |
| HTTP 432 (plan or key credit limit reached), HTTP 433 (pay-as-you-go limit reached), HTTP 402 | `QuotaExceededException` |
| HTTP 429 (too many requests), with `RetryAfter` | `RateLimitedException` |
| HTTP 400 (bad parameter, all Extract URLs invalid), 403 (Crawl/Map URL not supported), 422 (validation; the message names the field), other 4xx | `InvalidSearchRequestException` |
| HTTP 434 (live fetching temporarily at capacity), HTTP 5xx, network failure, timeout | `ProviderUnavailableException` |
| Malformed, empty or unexpected JSON | `ProviderResponseException` |
| Blank query, out-of-range request values | `ArgumentException` / `ArgumentOutOfRangeException` |

A search that succeeds with **no results** is not an error: `Results` is empty. Exception messages never contain
your API key.

The retry policy retries HTTP 429 and 503 up to 3 times before the exception is thrown; 432/433 (out of credits) are
not retried.

---

## Testing

Unit tests run in-process with a fake `HttpMessageHandler` and saved responses under `Data/`; no key is needed and
no credits are spent. From the repo root:

```shell
dotnet test --project test/DeepSigma.DataAccess.WebSearch.Tavily.Tests --filter-not-trait "Category=Live"
```

The live test calls Tavily (Usage, then one basic search, so one credit) and skips when `TAVILY_API_KEY` is not set:

```shell
dotnet test --project test/DeepSigma.DataAccess.WebSearch.Tavily.Tests --filter-trait "Category=Live"
```

---

## License

MIT. See the [LICENSE](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/blob/main/LICENSE) file.
