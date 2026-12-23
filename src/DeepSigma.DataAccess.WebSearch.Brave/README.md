# DeepSigma.DataAccess.WebSearch.Brave

[![NuGet](https://img.shields.io/nuget/v/DeepSigma.DataAccess.WebSearch.Brave.svg)](https://www.nuget.org/packages/DeepSigma.DataAccess.WebSearch.Brave)
[![.NET](https://img.shields.io/badge/.NET-11.0-512BD4)](https://dotnet.microsoft.com)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/blob/main/LICENSE)

A typed .NET client for the [Brave Search API](https://brave.com/search/api/): web, news, video and image search,
autosuggest and spellcheck. It also includes an `IWebSearchProvider` adapter, so Brave can be swapped with other
DeepSigma search providers (SearXNG, SerpApi, ...) or combined with them.

Built on `DeepSigma.DataAccess.Web` (request spacing, retries for 429/503) with source-generated `System.Text.Json`.

---

## Table of Contents

- [Getting Started](#getting-started)
- [Two ways to use it](#two-ways-to-use-it)
- [Configuration](#configuration)
- [API reference](#api-reference)
- [Search options (adapter)](#search-options-adapter)
- [Errors](#errors)
- [Testing](#testing)
- [License](#license)

---

## Getting Started

### Prerequisites

| Component | Version / notes |
|---|---|
| .NET | 11.0+ |
| Brave Search API key | Sent as the `X-Subscription-Token` header |

**Getting a key.** Sign up at the [Brave Search API dashboard](https://api-dashboard.search.brave.com/), subscribe to a
plan (a credit card is required, even for the free monthly credit), then create a key under
[API Keys](https://api-dashboard.search.brave.com/app/keys).

**Plan limits worth knowing** (from Brave's pricing page; check it for current numbers):

| Plan | Covers | Capacity | Price |
|---|---|---|---|
| Search | Web, news, videos, images | 50 requests/second | $5 per 1,000 requests |
| Autosuggest | `Suggest` | 100 requests/second | $5 per 10,000 requests |
| Spellcheck | `Spellcheck` | 100 requests/second | $5 per 10,000 requests |

Every plan includes $5 of free credit each month. Only successful requests are billed. Calling an endpoint your plan
does not include fails with `ProviderConfigurationException` (`OPTION_NOT_IN_PLAN`) or `AuthenticationFailedException`
(`RESOURCE_NOT_ALLOWED`).

### Installation

```shell
dotnet add package DeepSigma.DataAccess.WebSearch.Brave
```

### Quick Start

Set your key in the environment:

```powershell
$env:BRAVE_API_KEY = "<your key>"
```

A complete console app (`Program.cs`):

```csharp
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Brave;

var apiKey = Environment.GetEnvironmentVariable("BRAVE_API_KEY");
if (string.IsNullOrWhiteSpace(apiKey))
{
    Console.WriteLine("Set the BRAVE_API_KEY environment variable to your Brave Search API key.");
    return;
}

var brave = new BraveSearchAPI(apiKey);

try
{
    BraveWebSearchResponse response = await brave.Web.GetWebSearch("open source",
        new BraveWebSearchParameters { Count = 10, Country = "US", SearchLanguage = "en" });

    foreach (var result in response.Web?.Results ?? [])
        Console.WriteLine($"{result.Title} — {result.Url} ({result.Age})");
}
catch (AuthenticationFailedException ex)
{
    Console.WriteLine($"Check your API key: {ex.Message}");
}
catch (WebSearchException ex)
{
    Console.WriteLine($"Search failed ({ex.GetType().Name}): {ex.Message}");
}
```

Run it with `dotnet run`; you should see 10 results, each with its title, URL and age. If it fails, the message names
the Brave error code (for example `SUBSCRIPTION_TOKEN_INVALID` for a mistyped key); see [Errors](#errors).

---

## Two ways to use it

| Type | Returns | Use when |
|---|---|---|
| `BraveSearchAPI` | The full Brave responses for every endpoint (`Web`, `News`, `Videos`, `Images`, `Suggest`, `Spellcheck`) | You want everything Brave returns |
| `BraveSearchProvider` (`IWebSearchProvider`) | `IReadOnlyList<SearchHit>` (web results) in the shared, provider-neutral shape | You want Brave to be swappable with SearXNG/SerpApi, or to use it with `WebSearchClient`, `FallbackSearchProvider` or `MergedSearchProvider` |

```csharp
IWebSearchProvider search = new BraveSearchProvider(apiKey);
IReadOnlyList<SearchHit> hits = await search.SearchAsync("open source", new WebSearchOptions { ResultsPerPage = 10 });
// hits[0].Provider == "brave", hits[0].Rank == 1, hits[0].AdditionalData["age"] == "2 days ago"
```

### Dependency injection

```csharp
builder.Services.AddBraveSearch(options =>
{
    options.ApiKey = builder.Configuration["Brave:ApiKey"] ?? Environment.GetEnvironmentVariable("BRAVE_API_KEY");
});
```

This registers:

- `BraveSearchAPI` as a typed `HttpClient` that spaces requests by `RequestsPerSecond` (process-wide) and retries
  HTTP 429/503 with backoff (3 attempts);
- `BraveSearchProvider` as an `IWebSearchProvider` under the service key `"brave"`, and as the default
  `IWebSearchProvider` if none is registered yet.

Options are validated at startup in hosted apps (`ValidateOnStart`), otherwise on first use. A missing key fails with
`OptionsValidationException`. Never put the key in source control.

> Brave sends no `Retry-After` header, and answers both its per-second limit (`RATE_LIMITED`) and an exhausted monthly
> quota (`QUOTA_LIMITED`) with HTTP 429. The retry policy can't tell them apart, so a quota failure costs a few extra
> (unbilled) attempts before `QuotaExceededException` is thrown.

---

## Configuration

### `BraveOptions`

| Property | Type | Default | Rules |
|---|---|---|---|
| `ApiKey` | `string?` | — | **Required.** Never defaulted. Empty or whitespace throws; `null` means "not set". |
| `BaseUri` | `Uri` | `https://api.search.brave.com/res/v1/` | Absolute; a trailing `/` is added. |
| `Timeout` | `TimeSpan` | `00:00:15` | Greater than zero and at most 5 minutes. |
| `RequestsPerSecond` | `int` | `50` | 1–1000. Requests are spaced `1/RequestsPerSecond` apart. Lower it if your plan allows fewer. |
| `ApiVersion` | `string?` | `null` (latest) | `YYYY-MM-DD`, sent as `Api-Version`. |
| `UserAgent` | `string?` | `null` | Sent as `User-Agent`. |
| `JsonLogger` | `Action<string>?` | `null` | Receives every raw response body, including error bodies. Handy for logging or capturing fixtures. |

Invalid values throw as soon as they are set (or bound from configuration).

---

## API reference

Every endpoint has a method pair: `Get*` calls Brave, and the static `Get*FromJson` parses a saved body with no
network (useful for tests and replays).

| Group | Method | Endpoint | Parameters record | Notes |
|---|---|---|---|---|
| `Web` | `GetWebSearch` / `GetWebSearchFromJson` | `/web/search` | `BraveWebSearchParameters` | `count` 1–20, `offset` 0–9. Also returns news, videos, and raw `Discussions`/`Faq`/`Infobox`/`Locations`/`Mixed` JSON. |
| `News` | `GetNewsSearch` / `GetNewsSearchFromJson` | `/news/search` | `BraveNewsSearchParameters` | `count` 1–50, `offset` 0–9. Safe search defaults to strict. |
| `Videos` | `GetVideoSearch` / `GetVideoSearchFromJson` | `/videos/search` | `BraveVideoSearchParameters` | `count` 1–50, `offset` 0–9. |
| `Images` | `GetImageSearch` / `GetImageSearchFromJson` | `/images/search` | `BraveImageSearchParameters` | `count` 1–200, no pagination. Safe search is off/strict only (`Moderate` is sent as strict). |
| `Suggest` | `GetSuggestions` / `GetSuggestionsFromJson` | `/suggest/search` | `BraveSuggestParameters` | `count` 1–20. `Rich = true` needs a plan that includes it. |
| `Spellcheck` | `GetSpellcheck` / `GetSpellcheckFromJson` | `/spellcheck/search` | `BraveSpellcheckParameters` | Empty `Results` when nothing needed correcting. |

Queries are limited to 600 characters for web search and 400 for the other endpoints; longer queries throw
`ArgumentException` before any request is sent.

```csharp
var news = await brave.News.GetNewsSearch("space exploration",
    new BraveNewsSearchParameters { Freshness = BraveFreshness.PastDay, Count = 20 });

var q1 = await brave.Web.GetWebSearch("earnings report", new BraveWebSearchParameters
{
    Freshness = BraveFreshness.Between(new DateOnly(2024, 1, 1), new DateOnly(2024, 3, 31)),
    ResultFilter = BraveResultFilter.Web | BraveResultFilter.News,
    ExtraSnippets = true,
});

var completions = await brave.Suggest.GetSuggestions("hello wor");
var corrected = await brave.Spellcheck.GetSpellcheck("helo wrld");
```

Video `views` arrive from Brave as either a number or a string (`"1,234"`); both are read into `long?`.

---

## Search options (adapter)

`BraveSearchProvider` runs a web search. Pass a `WebSearchOptions` (shared by all providers) or a
`BraveSearchOptions` (adds Brave-only settings).

| Option | Brave parameter | Notes |
|---|---|---|
| `Page` | `offset` (`Page - 1`) | Brave serves at most 10 pages (`offset` 0–9). Pages after 10 return no hits, without a request. |
| `ResultsPerPage` | `count` | Clamped to Brave's maximum of 20. |
| `Language` | `search_lang` | Lower-cased. `pt` → `pt-br` (country BR) or `pt-pt`; `zh` → `zh-hant` (country TW/HK) or `zh-hans`; `no`/`nn` → `nb`. |
| `Country` | `country` | Upper-cased; `UK` → `GB`. |
| `SafeSearch` | `safesearch` | `Off`/`Moderate`/`Strict` → `off`/`moderate`/`strict`. |
| `TimeRange` | `freshness` | `Day`/`Week`/`Month`/`Year` → `pd`/`pw`/`pm`/`py`. |
| — | `text_decorations=false` | Always sent unless `BraveSearchOptions.TextDecorations` is set, so snippets are plain text. |
| `BraveSearchOptions.Freshness` | `freshness` | Overrides `TimeRange`; supports custom date ranges. |
| `BraveSearchOptions.ResultFilter` | `result_filter` | Only web results become hits either way. |
| `BraveSearchOptions.ExtraSnippets` | `extra_snippets` | Returned in `AdditionalData["extra_snippets"]`. Plan-dependent. |
| `BraveSearchOptions.Spellcheck`, `Goggles`, `Units`, `UiLanguage` | `spellcheck`, `goggles`, `units`, `ui_lang` | |

### How a Brave web result becomes a `SearchHit`

| `SearchHit` | From |
|---|---|
| `Url`, `Title`, `Snippet` | `url`, `title`, `description` |
| `Rank` | 1-based position among the returned web results |
| `PublishedAt` | `page_age` (ISO 8601), else `age` (`"January 5, 2024"` or `"3 days ago"`); best-effort, `null` if unreadable |
| `Category` | `"web"` |
| `DisplayUrl` | `meta_url.hostname` + `meta_url.path`, e.g. `brave.com › search › api` |
| `Author` | `profile.name` |
| `ThumbnailUrl` | `thumbnail.src` |
| `AdditionalData` | `age`, `page_age`, `page_fetched`, `language`, `family_friendly`, `is_live`, `subtype`, `favicon`, `extra_snippets` (only those present) |

`Score` and `Engine` stay `null`: Brave reports no score and uses its own index.

---

## Errors

Failures use the shared `WebSearchException` family from `DeepSigma.DataAccess.WebSearch.Abstraction`, with
`Provider == "brave"`. Brave's `error.code` decides first, because Brave answers an invalid key with HTTP 422 and both
rate limiting and quota exhaustion with HTTP 429. The HTTP status decides when there is no Brave error body.

| Condition | Exception |
|---|---|
| `SUBSCRIPTION_TOKEN_INVALID` (HTTP 422), `SUBSCRIPTION_NOT_FOUND`, `RESOURCE_NOT_ALLOWED`, HTTP 401/403 | `AuthenticationFailedException` |
| `RATE_LIMITED` (HTTP 429) | `RateLimitedException`, `RetryAfter` from `X-RateLimit-Reset` (1 second if absent) |
| `QUOTA_LIMITED` (HTTP 429), `USAGE_LIMIT_EXCEEDED`, `CREDIT_EXHAUSTED`, HTTP 402 | `QuotaExceededException` |
| `OPTION_NOT_IN_PLAN`, `API_VERSION_NOT_FOUND`, HTTP 404 | `ProviderConfigurationException` |
| `INVALID_URL`, other HTTP 400/422 and 4xx | `InvalidSearchRequestException` |
| Network failure or timeout, HTTP 5xx, `INTERNAL` | `ProviderUnavailableException` |
| Malformed or empty JSON | `ProviderResponseException` |
| Blank or too-long query | `ArgumentException` |

Each message includes the HTTP status, Brave's error code and its `detail` text. The error codes are available as
constants on `BraveErrorCodes`. A search that succeeds with no results is not an error.

---

## Testing

Unit tests run in-process with a fake `HttpMessageHandler`; no key is needed. From the repo root:

```shell
dotnet test --project test/DeepSigma.DataAccess.WebSearch.Brave.Tests --filter-not-trait "Category=Live"
```

The live test makes one billed request and skips when `BRAVE_API_KEY` is unset:

```shell
dotnet test --project test/DeepSigma.DataAccess.WebSearch.Brave.Tests --filter-trait "Category=Live"
```

See the [test README](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/tree/main/test/DeepSigma.DataAccess.WebSearch.Brave.Tests)
for how the JSON fixtures were made and how to re-capture them.

---

## License

MIT. See the [LICENSE](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/blob/main/LICENSE) file.
Search results are provided by Brave Search; follow Brave's API terms of use when displaying or storing them.
