# DeepSigma.DataAccess.WebSearch.SerpApi

[![NuGet](https://img.shields.io/nuget/v/DeepSigma.DataAccess.WebSearch.SerpApi.svg)](https://www.nuget.org/packages/DeepSigma.DataAccess.WebSearch.SerpApi)
[![.NET](https://img.shields.io/badge/.NET-11.0-512BD4)](https://dotnet.microsoft.com)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/blob/main/LICENSE)

A typed .NET client for [SerpApi](https://serpapi.com) (serpapi.com, the hosted search-results API, not Serper.dev).
It covers the Search API (typed Google results, plus any other SerpApi engine), the Account API and the Locations
API. It also includes an `IWebSearchProvider` adapter, so SerpApi can be swapped with other DeepSigma search
providers (SearXNG, Brave, ...) or combined with them.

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
| SerpApi API key | Sign up at [serpapi.com](https://serpapi.com/users/sign_up), then copy the key from [Manage API Key](https://serpapi.com/manage-api-key) |

> **SerpApi bills per search.** Each successful search costs one credit from your monthly plan. The free plan has
> 250 searches a month (50 an hour); paid plans start at 1,000 a month. Identical searches repeated within an hour
> are served from SerpApi's cache and are free (`NoCache = true` forces a fresh, billed search). Errored or failed
> searches are not billed, and a search costs the same whether it returns 100 results or none. The Account and
> Locations APIs are free. Check [pricing](https://serpapi.com/pricing) for current plans.

Keep the key out of source code. The samples read it from the `SERPAPI_API_KEY` environment variable:

```powershell
$env:SERPAPI_API_KEY = "your-key"
```

### Installation

```shell
dotnet add package DeepSigma.DataAccess.WebSearch.SerpApi
```

### Quick Start

A complete console app (`Program.cs`) that checks your remaining searches, then searches Google:

```csharp
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.SerpApi;

var apiKey = Environment.GetEnvironmentVariable("SERPAPI_API_KEY");
if (string.IsNullOrWhiteSpace(apiKey))
{
    Console.WriteLine("Set the SERPAPI_API_KEY environment variable first.");
    return;
}

var serpApi = new SerpApiAPI(apiKey);

try
{
    SerpApiAccount? account = await serpApi.Account.GetAccount();   // free
    Console.WriteLine($"{account?.PlanName}: {account?.TotalSearchesLeft} searches left");

    GoogleSearchResponse? response = await serpApi.Search.GetGoogleSearch(   // one credit
        "coffee", new SerpApiSearchOptions { Language = "en", Country = "us" });

    if (response?.AnswerBox is { } answer)
        Console.WriteLine($"Answer: {answer.Answer ?? answer.Snippet}");

    foreach (var result in response?.OrganicResults ?? [])
        Console.WriteLine($"{result.Position}. {result.Title} — {result.Link}");
}
catch (AuthenticationFailedException)
{
    Console.WriteLine("SerpApi rejected the API key. Check SERPAPI_API_KEY.");
}
catch (QuotaExceededException)
{
    Console.WriteLine("The SerpApi account has run out of searches.");
}
catch (WebSearchException ex)
{
    Console.WriteLine($"Search failed ({ex.GetType().Name}): {ex.Message}");
}
```

Run it with `dotnet run`; you should see your plan, then about 10 numbered Google results. If it fails, the
[Errors](#errors) table says what each exception means; see also
[Troubleshooting](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo#troubleshooting).

---

## Two ways to use it

| Type | Returns | Use when |
|---|---|---|
| `SerpApiAPI` | Typed SerpApi responses: `GoogleSearchResponse` (organic results, answer box, knowledge graph, related questions, pagination, metadata), `SerpApiAccount`, `SerpApiLocation` | You want everything SerpApi returns |
| `SerpApiSearchProvider` (`IWebSearchProvider`) | `IReadOnlyList<SearchHit>` in the shared, provider-neutral shape | You want SerpApi to be swappable with SearXNG/Brave, or to use it with `WebSearchClient`, `FallbackSearchProvider` or `MergedSearchProvider` |

```csharp
IWebSearchProvider search = new SerpApiSearchProvider(apiKey);
IReadOnlyList<SearchHit> hits = await search.SearchAsync("open source", new WebSearchOptions { ResultsPerPage = 10 });
// hits[0].Provider == "serpapi", hits[0].Engine == "google", hits[0].Rank == SerpApi's position
```

Each `SearchHit` maps `link` → `Url`, `title` → `Title`, `snippet` → `Snippet`, `position` → `Rank`,
`displayed_link` → `DisplayUrl`, `thumbnail` → `ThumbnailUrl`, `author` → `Author`, and `date` → `PublishedAt` when
the date is recognizable (`Mar 3, 2024`, `3 days ago`, ...). `source`, `date` (raw), `favicon`, `redirect_link`,
`snippet_highlighted_words`, `sitelinks`, `cached_page_link` and `related_pages_link` are in `AdditionalData`.

### Dependency injection

```csharp
builder.Services.AddSerpApi(options =>
    options.ApiKey = builder.Configuration["SERPAPI_API_KEY"]);
```

This registers:

- `SerpApiAPI` as a typed `HttpClient` with a retry policy for HTTP 429/503 (honoring `Retry-After`, 3 attempts);
- `SerpApiSearchProvider` as an `IWebSearchProvider` under the service key `"serpapi"`, and as the default
  `IWebSearchProvider` if none is registered yet.

Options are validated at startup in hosted apps (`ValidateOnStart`), otherwise on first use. A missing key fails
validation; it is never defaulted.

---

## API reference

Every endpoint has a `Get*` method that calls SerpApi and a static `Get*FromJson` that parses a saved response
without a network call (useful for tests and replaying captures).

### `serpApi.Search` (`/search.json`, one credit per uncached search)

| Method | Returns | Notes |
|---|---|---|
| `GetGoogleSearch(query, options?)` | `GoogleSearchResponse` | Always `engine=google`. Typed `organic_results`, `answer_box`, `knowledge_graph`, `related_questions`, `search_metadata`, `search_parameters`, `search_information`, `pagination`, `serpapi_pagination` |
| `GetSearch(query, options?)` | `SerpApiSearchResponse` | Engine from `SerpApiSearchOptions.Engine` (default `google`); the shape most engines share. Other blocks are in `AdditionalData` as raw JSON |
| `GetSearchJson(engine, parameters)` | `string` | Raw JSON for any engine and parameters, e.g. `("youtube", new Dictionary<string, string> { ["search_query"] = "cats" })` |

When a search finds nothing, SerpApi answers HTTP 200 with `"error": "Google hasn't returned any results for this
query."`. That is not an exception: the response parses with empty `OrganicResults`, the message in `Error`, and
`SearchInformation.OrganicResultsState == "Fully empty"`.

### `serpApi.Account` (`/account.json`, free)

`GetAccount()` → `SerpApiAccount`: plan, `SearchesPerMonth`, `PlanSearchesLeft`, `TotalSearchesLeft`,
`ThisMonthUsage`, `ThisHourSearches`, `AccountRateLimitPerHour`, ... Use it to check your balance before a batch.

### `serpApi.Locations` (`/locations.json`, free, no key sent)

`GetLocations(query?, limit?)` → `List<SerpApiLocation>`, ordered by reach. Pass a result's `CanonicalName` as
`SerpApiSearchOptions.Location`.

```csharp
var austin = (await serpApi.Locations.GetLocations("Austin", limit: 1))?.FirstOrDefault();
var local = await serpApi.Search.GetGoogleSearch("coffee", new SerpApiSearchOptions { Location = austin?.CanonicalName });
```

---

## Configuration

### `SerpApiOptions`

| Property | Default | Notes |
|---|---|---|
| `ApiKey` | none (required) | Sent as the `api_key` query parameter. Blank values are rejected |
| `BaseUri` | `https://serpapi.com/` | Must be absolute. Change only for testing or a proxy |
| `Timeout` | 60 s | Per request; greater than zero, at most 5 minutes. Uncached searches scrape live and can take several seconds |
| `JsonLogger` | `null` | Receives every raw response body (also failed ones) before parsing, e.g. to capture fixtures |

`new SerpApiAPI(apiKey, options?)` builds its own `HttpClient` with the same 429/503 retry policy as the DI
registration; `new SerpApiAPI(httpClient, options)` uses yours.

---

## Search options

Pass a plain `WebSearchOptions` for provider-neutral code, or a `SerpApiSearchOptions` for SerpApi extras.

| Shared option | SerpApi parameter | Notes |
|---|---|---|
| `Page` | `start` = (Page − 1) × page size | Page size is `ResultsPerPage`, or 10. Not sent for page 1 |
| `ResultsPerPage` | `num` | Google may return fewer results than asked |
| `Language` | `hl` | Lower-cased, e.g. `en` |
| `Country` | `gl` | Lower-cased, e.g. `us` |
| `SafeSearch` | `safe` | `Off` → `off`; `Moderate` and `Strict` → `active` (Google has one filtering level) |
| `TimeRange` | `tbs` | `qdr:d` / `qdr:w` / `qdr:m` / `qdr:y`. **Google engine only**; ignored for other engines |

| `SerpApiSearchOptions` extra | Parameter | Notes |
|---|---|---|
| `Engine` | `engine` | Default `google`; e.g. `bing`, `duckduckgo`, `google_news` |
| `Location` | `location` | Use a `CanonicalName` from the Locations API |
| `Device` | `device` | `Desktop` (SerpApi's default), `Tablet`, `Mobile` |
| `NoCache` | `no_cache` | `true` forces a fresh (billed) search |
| `GoogleDomain` | `google_domain` | e.g. `google.co.uk` |
| `AdditionalParameters` | as given | Raw parameters such as `tbm=nws`; override generated ones. `api_key` is ignored here |

Engines other than Google receive the same parameter names (`q`, `num`, `start`, `hl`, `gl`, `safe`); engines that
use different names ignore them, so use `AdditionalParameters` for their own.

---

## Errors

Failures use the shared `WebSearchException` family from `DeepSigma.DataAccess.WebSearch.Abstraction`, with
`Provider == "serpapi"`. SerpApi puts a reason in an `error` field, sometimes with HTTP 200 and sometimes with a
4xx/5xx status; the message decides the exception where it can, otherwise the status does:

| Condition | Exception |
|---|---|
| "Invalid API key…", HTTP 401, HTTP 403 (account deleted or not permitted) | `AuthenticationFailedException` |
| "Your account has run out of searches." (HTTP 429), HTTP 402 | `QuotaExceededException` |
| Hourly throughput limit, other HTTP 429, with `RetryAfter` | `RateLimitedException` |
| Missing or invalid parameter (HTTP 400), HTTP 404, HTTP 410 (expired search), other in-body errors | `InvalidSearchRequestException` |
| "…Please try again later.", HTTP 5xx, network failure, timeout | `ProviderUnavailableException` |
| Malformed, empty or unexpected JSON | `ProviderResponseException` |
| Blank query, `limit < 1` | `ArgumentException` / `ArgumentOutOfRangeException` |

A search that succeeds with **no results** is not an error (see [API reference](#api-reference)). Exception
messages never contain your API key.

The retry policy retries HTTP 429 and 503 up to 3 times before the exception is thrown. An account that is out of
searches also gets HTTP 429, so those retries only add a short delay (failed searches are not billed).

---

## Testing

Unit tests run in-process with a fake `HttpMessageHandler` and saved responses under `Data/`; no key is needed and
no credits are spent. From the repo root:

```shell
dotnet test --project test/DeepSigma.DataAccess.WebSearch.SerpApi.Tests --filter-not-trait "Category=Live"
```

The live test calls SerpApi (the Account API, then one Google search, so at most one credit) and skips when
`SERPAPI_API_KEY` is not set:

```shell
dotnet test --project test/DeepSigma.DataAccess.WebSearch.SerpApi.Tests --filter-trait "Category=Live"
```

---

## License

MIT. See the [LICENSE](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/blob/main/LICENSE) file.
