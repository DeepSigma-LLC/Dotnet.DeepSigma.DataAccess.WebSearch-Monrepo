# DeepSigma.DataAccess.WebSearch.Serper

[![NuGet](https://img.shields.io/nuget/v/DeepSigma.DataAccess.WebSearch.Serper.svg)](https://www.nuget.org/packages/DeepSigma.DataAccess.WebSearch.Serper)
[![.NET](https://img.shields.io/badge/.NET-11.0-512BD4)](https://dotnet.microsoft.com)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/blob/main/LICENSE)

A typed .NET client for [Serper](https://serper.dev) (serper.dev, the Google SERP API). It is **not** SerpApi
(serpapi.com): they are separate companies with different APIs, keys and pricing, and SerpApi has its own package,
`DeepSigma.DataAccess.WebSearch.SerpApi`. This package covers Serper's Google web search, News, Images, Videos,
Places, Shopping, Scholar and Autocomplete endpoints. It also includes an `IWebSearchProvider` adapter, so Serper can
be swapped with other DeepSigma search providers (SearXNG, Brave, SerpApi, ...) or combined with them.

Built on `DeepSigma.DataAccess.Web` (retries 429/503 honoring `Retry-After`) with source-generated `System.Text.Json`.

---

## Table of Contents

- [Getting Started](#getting-started)
- [Two ways to use it](#two-ways-to-use-it)
- [API reference](#api-reference)
- [Configuration](#configuration)
- [Search options](#search-options)
- [Errors](#errors)
- [Serper vs SerpApi](#serper-vs-serpapi)
- [Testing](#testing)
- [License](#license)

---

## Getting Started

### Prerequisites

| Component | Notes |
|---|---|
| .NET | 11.0+ |
| Serper API key | Sign up at [serper.dev](https://serper.dev) (no credit card needed), then copy the key from the dashboard's API Key page |

> **Serper bills in credits.** New accounts get 2,500 free queries. After that you buy prepaid credit packs (no
> subscription); credits are valid for 6 months, and pack size sets your rate limit (50 queries a second on the
> smallest pack, up to 300). Credits are deducted for successful responses only, and when the balance is zero new
> requests are refused. A plain request costs one credit; asking for more results per page can cost more. Every
> response reports what it cost in `Credits`. Check [serper.dev](https://serper.dev) for current prices.

Keep the key out of source code. The samples read it from the `SERPER_API_KEY` environment variable:

```powershell
$env:SERPER_API_KEY = "your-key"
```

### Installation

```shell
dotnet add package DeepSigma.DataAccess.WebSearch.Serper
```

### Quick Start

A complete console app (`Program.cs`) that searches Google through Serper:

```csharp
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Serper;

var apiKey = Environment.GetEnvironmentVariable("SERPER_API_KEY");
if (string.IsNullOrWhiteSpace(apiKey))
{
    Console.WriteLine("Set the SERPER_API_KEY environment variable first.");
    return;
}

var serper = new SerperAPI(apiKey);

try
{
    SerperSearchResponse? response = await serper.Search.GetSearch(
        "coffee", new SerperSearchOptions { Language = "en", Country = "us" });

    if (response?.AnswerBox is { } answer)
        Console.WriteLine($"Answer: {answer.Answer ?? answer.Snippet}");

    foreach (var result in response?.Organic ?? [])
        Console.WriteLine($"{result.Position}. {result.Title} — {result.Link}");

    Console.WriteLine($"Credits used: {response?.Credits}");
}
catch (AuthenticationFailedException)
{
    Console.WriteLine("Serper rejected the API key. Check SERPER_API_KEY.");
}
catch (QuotaExceededException)
{
    Console.WriteLine("The Serper account is out of credits.");
}
catch (WebSearchException ex)
{
    Console.WriteLine($"Search failed ({ex.GetType().Name}): {ex.Message}");
}
```

Run it with `dotnet run`; you should see about 10 numbered Google results and the credits the search cost. If it
fails, the [Errors](#errors) table says what each exception means; see also
[Troubleshooting](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo#troubleshooting).

---

## Two ways to use it

| Type | Returns | Use when |
|---|---|---|
| `SerperAPI` | Typed Serper responses: `SerperSearchResponse` (organic, knowledge graph, answer box, top stories, people also ask, related searches), plus news, images, videos, places, shopping, scholar and autocomplete responses | You want everything Serper returns |
| `SerperSearchProvider` (`IWebSearchProvider`) | `IReadOnlyList<SearchHit>` in the shared, provider-neutral shape | You want Serper to be swappable with SearXNG/Brave/SerpApi, or to use it with `WebSearchClient`, `FallbackSearchProvider` or `MergedSearchProvider` |

```csharp
IWebSearchProvider search = new SerperSearchProvider(apiKey);
IReadOnlyList<SearchHit> hits = await search.SearchAsync("open source", new WebSearchOptions { ResultsPerPage = 10 });
// hits[0].Provider == "serper", hits[0].Engine == "google", hits[0].Rank == 1
```

Each `SearchHit` maps `link` → `Url`, `title` → `Title`, `snippet` → `Snippet`, and `date` → `PublishedAt` when the
date is recognizable (`Mar 3, 2024`, `3 days ago`, ...). `Rank` counts from the first result overall (page 2 of 10
starts at 11). Serper's own `position`, the raw `date`, `sitelinks`, `attributes`, `rating`, `ratingCount` and any
unmodeled fields are in `AdditionalData`.

### Dependency injection

```csharp
builder.Services.AddSerper(options =>
    options.ApiKey = builder.Configuration["SERPER_API_KEY"]);
```

This registers:

- `SerperAPI` as a typed `HttpClient` with a retry policy for HTTP 429/503 (honoring `Retry-After`, 3 attempts);
- `SerperSearchProvider` as an `IWebSearchProvider` under the service key `"serper"`, and as the default
  `IWebSearchProvider` if none is registered yet.

Options are validated at startup in hosted apps (`ValidateOnStart`), otherwise on first use. A missing key fails
validation; it is never defaulted.

---

## API reference

Every request is a `POST` to `https://google.serper.dev/<endpoint>` with a JSON body and the key in the `X-API-KEY`
header. Every endpoint has a `Get*` method that calls Serper and a static `Get*FromJson` that parses a saved response
without a network call (useful for tests and replaying captures). Every response has `SearchParameters` (what Serper
used), `Credits` (what it cost) and `AdditionalData` (unmodeled blocks as raw JSON).

| Group | Method | Endpoint | Returns |
|---|---|---|---|
| `serper.Search` | `GetSearch(query, options?)` | `/search` | `SerperSearchResponse`: `Organic`, `KnowledgeGraph`, `AnswerBox`, `TopStories`, `PeopleAlsoAsk`, `RelatedSearches` |
| `serper.News` | `GetNewsSearch(query, options?)` | `/news` | `SerperNewsResponse.News` |
| `serper.Images` | `GetImageSearch(query, options?)` | `/images` | `SerperImagesResponse.Images` |
| `serper.Videos` | `GetVideoSearch(query, options?)` | `/videos` | `SerperVideosResponse.Videos` |
| `serper.Places` | `GetPlaceSearch(query, options?)` | `/places` | `SerperPlacesResponse.Places` (address, coordinates, rating, phone, ...) |
| `serper.Shopping` | `GetShoppingSearch(query, options?)` | `/shopping` | `SerperShoppingResponse.Shopping` (price, merchant, rating, ...) |
| `serper.Scholar` | `GetScholarSearch(query, options?)` | `/scholar` | `SerperScholarResponse.Organic` (publication info, year, citations, PDF) |
| `serper.Autocomplete` | `GetAutocomplete(query, options?)` | `/autocomplete` | `SerperAutocompleteResponse.Suggestions` |

A search that finds nothing is not an error: the response parses with empty lists.

```csharp
var local = await serper.Places.GetPlaceSearch("coffee",
    new SerperSearchOptions { Location = "Austin, Texas, United States", Country = "us" });
var recent = await serper.News.GetNewsSearch("rate decision",
    new SerperSearchOptions { Freshness = SerperTimeRange.Hour });
```

---

## Configuration

### `SerperOptions`

| Property | Default | Notes |
|---|---|---|
| `ApiKey` | none (required) | Sent in the `X-API-KEY` header, never in the URL. Blank values are rejected |
| `BaseUri` | `https://google.serper.dev/` | Must be absolute. Change only for testing or a proxy |
| `Timeout` | 30 s | Per request; greater than zero, at most 5 minutes |
| `JsonLogger` | `null` | Receives every raw response body (also failed ones) before parsing, e.g. to capture fixtures |

`new SerperAPI(apiKey, options?)` builds its own `HttpClient` with the same 429/503 retry policy as the DI
registration; `new SerperAPI(httpClient, options)` uses yours.

---

## Search options

Pass a plain `WebSearchOptions` for provider-neutral code, or a `SerperSearchOptions` for Serper extras.

| Shared option | Serper field | Notes |
|---|---|---|
| `Page` | `page` | Not sent for page 1 |
| `ResultsPerPage` | `num` | Serper accepts 10, 20, 30, 40, 50 or 100, so the value is rounded up (e.g. 15 → 20). The native client returns what Serper returns; `SerperSearchProvider` picks a size and page that cover the wanted window and trims the hits to exactly `ResultsPerPage` |
| `Language` | `hl` | Lower-cased, e.g. `en` |
| `Country` | `gl` | Lower-cased, e.g. `us` |
| `TimeRange` | `tbs` | `qdr:d` / `qdr:w` / `qdr:m` / `qdr:y` |
| `SafeSearch` | — | **Ignored**: Serper has no safe-search parameter |

| `SerperSearchOptions` extra | Serper field | Notes |
|---|---|---|
| `Location` | `location` | e.g. `Austin, Texas, United States` |
| `Autocorrect` | `autocorrect` | `false` searches the exact spelling; unset uses Serper's default (on) |
| `Freshness` | `tbs` | `SerperTimeRange.Hour` (`qdr:h`), `Day`, `Week`, `Month`, `Year`. Overrides `TimeRange` |
| `Tbs` | `tbs` | Raw value, e.g. `cdr:1,cd_min:1/1/2024,cd_max:6/30/2024`. Overrides `Freshness` and `TimeRange` |

`Autocomplete` sends only `q`, `gl`, `hl` and `location`; paging and time filters do not apply there. Larger pages
can cost more credits, so leave `ResultsPerPage` unset (10) unless you need more.

---

## Errors

Failures use the shared `WebSearchException` family from `DeepSigma.DataAccess.WebSearch.Abstraction`, with
`Provider == "serper"`. Serper answers errors with a 4xx/5xx status and a body such as
`{"message":"Unauthorized.","statusCode":403}` (a malformed request can get a plain "Bad Request" page instead). The
message decides the exception where it can, otherwise the status does:

| Condition | Exception |
|---|---|
| Invalid or missing key (`"Unauthorized."`, HTTP 403), HTTP 401 | `AuthenticationFailedException` |
| Out of credits (a message about credits, e.g. `"Not enough credits"`), HTTP 402 | `QuotaExceededException` |
| HTTP 429 or a rate-limit message, with `RetryAfter` | `RateLimitedException` |
| Other HTTP 4xx (bad parameters, malformed body) | `InvalidSearchRequestException` |
| HTTP 5xx, network failure, timeout | `ProviderUnavailableException` |
| Malformed, empty or unexpected JSON | `ProviderResponseException` |
| Blank query | `ArgumentException` |

The same error shape inside an HTTP 200 also throws, so it never parses as an empty result. Exception messages never
contain your API key. The retry policy retries HTTP 429 and 503 up to 3 times before the exception is thrown.

---

## Serper vs SerpApi

Both sell Google results as JSON, which makes the names easy to mix up. They are different services:

| | Serper (this package) | SerpApi (`DeepSigma.DataAccess.WebSearch.SerpApi`) |
|---|---|---|
| Site | [serper.dev](https://serper.dev) | [serpapi.com](https://serpapi.com) |
| Request | `POST https://google.serper.dev/<endpoint>`, JSON body | `GET https://serpapi.com/search.json?engine=...` |
| Key | `X-API-KEY` header | `api_key` query parameter |
| Engines | Google only (web, news, images, videos, places, shopping, scholar, autocomplete) | Google plus Bing, DuckDuckGo, YouTube and many more |
| Billing | Prepaid credit packs, 2,500 free queries | Monthly plans, 250 free searches a month |
| Env var / provider name | `SERPER_API_KEY` / `"serper"` | `SERPAPI_API_KEY` / `"serpapi"` |

A key for one does not work with the other.

---

## Testing

Unit tests run in-process with a fake `HttpMessageHandler` and saved responses under `Data/`; no key is needed and
no credits are spent. From the repo root:

```shell
dotnet test --project test/DeepSigma.DataAccess.WebSearch.Serper.Tests --filter-not-trait "Category=Live"
```

The live test calls Serper (one search and one autocomplete, about two credits) and skips when `SERPER_API_KEY` is
not set:

```shell
dotnet test --project test/DeepSigma.DataAccess.WebSearch.Serper.Tests --filter-trait "Category=Live"
```

---

## License

MIT. See the [LICENSE](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/blob/main/LICENSE) file.
