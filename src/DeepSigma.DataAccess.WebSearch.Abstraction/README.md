# DeepSigma.DataAccess.WebSearch.Abstraction

[![NuGet](https://img.shields.io/nuget/v/DeepSigma.DataAccess.WebSearch.Abstraction)](https://www.nuget.org/packages/DeepSigma.DataAccess.WebSearch.Abstraction)
[![.NET](https://img.shields.io/badge/.NET-11.0-512BD4)](https://dotnet.microsoft.com)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/blob/main/LICENSE)

The shared vocabulary for DeepSigma web search: three small interfaces (search, fetch, extract), the records that flow
between them, provider-neutral search options, and one error family that every provider uses. Write your code against
these types and any provider (SearXNG, Brave, SerpApi, ...) can be swapped in without changes. No dependencies.

---

## Table of Contents

- [Getting Started](#getting-started)
- [How the pieces fit](#how-the-pieces-fit)
- [Interfaces](#interfaces)
- [Models](#models)
- [Search options](#search-options)
- [Errors](#errors)
- [Implementing a provider](#implementing-a-provider)
- [Requirements](#requirements)
- [License](#license)

---

## Getting Started

**Who this package is for:** application code that wants to depend on interfaces rather than a specific provider,
and library authors writing a new provider, fetcher or extractor. It needs no running services.

**Want something that works out of the box?** Install the ready-made implementations; they pull this package in automatically:

| Need | Package |
|---|---|
| Search with SearXNG | [`DeepSigma.DataAccess.WebSearch.Searxng`](https://www.nuget.org/packages/DeepSigma.DataAccess.WebSearch.Searxng) |
| Fetch HTML and extract article content | [`DeepSigma.DataAccess.WebSearch.ContentExtraction`](https://www.nuget.org/packages/DeepSigma.DataAccess.WebSearch.ContentExtraction) |
| Search → fetch → extract in one call, fallback/merged providers | [`DeepSigma.DataAccess.WebSearch.Client`](https://www.nuget.org/packages/DeepSigma.DataAccess.WebSearch.Client) |

To see them working together, run the [demo app](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/tree/main/src/DeepSigma.DataAccess.WebSearch.DemoApp).

```shell
dotnet add package DeepSigma.DataAccess.WebSearch.Abstraction
```

**Code against the interfaces.** This works with any provider, fetcher and extractor:

```csharp
using DeepSigma.DataAccess.WebSearch.Abstraction;

public static class FirstResult
{
    public static async Task<ExtractedContent?> GetAsync(
        IWebSearchProvider search,
        IPageFetcher fetcher,
        IContentExtractor extractor,
        string query,
        CancellationToken ct = default)
    {
        IReadOnlyList<SearchHit> hits = await search.SearchAsync(query, new WebSearchOptions { Language = "en" }, ct);
        if (hits.Count == 0) return null;

        FetchedPage page = await fetcher.FetchAsync(hits[0], ct);   // extension overload: fetches hit.Url
        return await extractor.ExtractAsync(page, ct);
    }
}
```

---

## How the pieces fit

```
query ──► IWebSearchProvider ──► SearchHit[] ──► IPageFetcher ──► FetchedPage ──► IContentExtractor ──► ExtractedContent
          (SearXNG, Brave, ...)                  (HTTP, browser)                  (SmartReader, ...)
```

Searching and extracting are independent: the fetcher takes a URL, and the extractor takes only the fetched page.
Pairing a hit with its content is the caller's job (the Client package does it for you).

---

## Interfaces

| Interface | Member | Notes |
|---|---|---|
| `IWebSearchProvider` | `string Name` | Short lower-case name (`searxng`, `brave`, ...). Recorded on every hit and used as the DI service key. |
| | `Task<IReadOnlyList<SearchHit>> SearchAsync(string query, WebSearchOptions? options = null, CancellationToken ct = default)` | Hits in rank order; empty when nothing was found. Throws a [`WebSearchException`](#errors) when the search fails. |
| `IPageFetcher` | `Task<FetchedPage> FetchAsync(Uri url, CancellationToken ct = default)` | Plus extension overloads `FetchAsync(string url)` and `FetchAsync(SearchHit hit)`. Throws when the page can't be fetched. |
| `IContentExtractor` | `Task<ExtractedContent> ExtractAsync(FetchedPage page, CancellationToken ct = default)` | Nothing readable gives an empty `MainText`, not an exception. |

---

## Models

All models are immutable `sealed record`s. Required values are constructor parameters; everything else is an
`init` property that is `null` (or empty) when unknown.

### `SearchHit`

`new SearchHit(string Url, string? Title, string? Snippet, string Provider)`. `Url` and `Provider` must not be blank.

| Property | Type | Description |
|---|---|---|
| `Url`, `Title`, `Snippet`, `Provider` | | From the constructor. |
| `Rank` | `int?` | 1-based position in the provider's results. Comparable across providers. |
| `Score` | `double?` | Provider-specific relevance score (e.g. SearXNG). Not comparable across providers. |
| `Engine` / `Engines` | `string?` / `IReadOnlyList<string>` | The underlying engine(s) behind a meta-search provider, e.g. `bing`. |
| `PublishedAt` | `DateTimeOffset?` | Publication date reported by the provider. |
| `RetrievedAt` | `DateTimeOffset` | When the hit was returned (UTC). |
| `Category`, `DisplayUrl`, `Author`, `ThumbnailUrl`, `ImageUrl`, `EmbedUrl` | `string?` | Optional metadata. |
| `AdditionalData` | `IReadOnlyDictionary<string, object?>` | Provider-specific extras with no typed property. |

### `FetchedPage`

`new FetchedPage(Uri Url, string Html, HttpStatusCode StatusCode, DateTimeOffset FetchedAt)`, plus `ContentType`,
`FinalUrl` (after redirects) and the computed `EffectiveUrl` (`FinalUrl ?? Url`).

### `ExtractedContent`

`new ExtractedContent(FetchedPage Page, string MainText)`, plus `Title`, `Excerpt`, `Byline`, `Language`,
`PublishedAt`, `AdditionalData`, and the computed `Url` (the page's `EffectiveUrl`) and `HasText`.

---

## Search options

`WebSearchOptions` is the set of options every provider understands. All are optional; unset means "provider default".
A provider that can't honor an option ignores it (and documents that), it never throws.

| Option | Type | Validation | Meaning |
|---|---|---|---|
| `Page` | `int` | ≥ 1 (default 1) | 1-based results page. |
| `ResultsPerPage` | `int?` | 1–100 | Page size; providers clamp to their own maximum. |
| `Language` | `string?` | | ISO 639-1, e.g. `en`. |
| `Country` | `string?` | | ISO 3166-1 alpha-2, e.g. `us`. |
| `SafeSearch` | `SafeSearch?` | | `Off`, `Moderate`, `Strict`. |
| `TimeRange` | `TimeRange?` | | `Day`, `Week`, `Month`, `Year`. |

Invalid values throw `ArgumentOutOfRangeException` as soon as they are set.

`WebSearchOptions` is an open record. Providers add their own settings by deriving from it, e.g.
`SearxngSearchOptions : WebSearchOptions` adds `Engines` and `Categories`. Pass a plain `WebSearchOptions` to stay
provider-agnostic, or the derived type to use provider features. `with` expressions keep the derived type.

---

## Errors

Every provider reports failures with one `closed` exception hierarchy. Because it is closed, a `switch` that handles
every kind needs no default arm, and the compiler warns if a future version adds a kind you don't handle.

| Exception | Meaning | Retry / fall back? |
|---|---|---|
| `ProviderUnavailableException` | Network failure, timeout, HTTP 5xx | Yes, usually transient |
| `RateLimitedException` | HTTP 429; `RetryAfter` when the provider said | Yes, after waiting |
| `QuotaExceededException` | Plan or monthly quota used up | Another provider, yes |
| `AuthenticationFailedException` | Missing or invalid API key | Another provider, yes |
| `ProviderConfigurationException` | Reachable but misconfigured (e.g. SearXNG with JSON disabled) | Another provider, yes |
| `ProviderResponseException` | The response couldn't be understood | Another provider, yes |
| `InvalidSearchRequestException` | The request itself was rejected (bad query/parameters) | No, it fails everywhere |

All derive from `WebSearchException`, which carries `Provider` (the provider's name) and keeps the provider's native
error as `InnerException`.

```csharp
string advice = error switch
{
    ProviderUnavailableException => "Provider is down; try again later.",
    RateLimitedException r => $"Slow down; retry in {r.RetryAfter?.TotalSeconds ?? 60}s.",
    QuotaExceededException => "Quota used up.",
    AuthenticationFailedException => "Check the API key.",
    ProviderConfigurationException => "Fix the provider's configuration.",
    ProviderResponseException => "Unexpected response.",
    InvalidSearchRequestException => "Check the query.",
};   // no default arm needed
```

---

## Implementing a provider

```csharp
using DeepSigma.DataAccess.WebSearch.Abstraction;

public sealed record MySearchOptions : WebSearchOptions
{
    public string? Region { get; init; }   // a provider-only extra
}

public sealed class MySearchProvider(HttpClient http) : IWebSearchProvider
{
    public string Name => "mysearch";

    public async Task<IReadOnlyList<SearchHit>> SearchAsync(string query, WebSearchOptions? options = null, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);
        var region = (options as MySearchOptions)?.Region;

        HttpResponseMessage response;
        try
        {
            response = await http.GetAsync($"https://api.example.com/search?q={Uri.EscapeDataString(query)}&region={region}", ct);
        }
        catch (HttpRequestException ex)
        {
            throw new ProviderUnavailableException(Name, "Could not reach mysearch.", ex);
        }

        if ((int)response.StatusCode == 429)
            throw new RateLimitedException(Name, "mysearch is rate limiting.", response.Headers.RetryAfter?.Delta);
        if (!response.IsSuccessStatusCode)
            throw new ProviderUnavailableException(Name, $"mysearch failed with HTTP {(int)response.StatusCode}.");

        // ... parse the body, then map each result:
        return [new SearchHit("https://example.com", "Example", "A snippet", Name) { Rank = 1 }];
    }
}
```

Guidelines: map every shared option you can; read extras from your derived options; throw only `WebSearchException`
subtypes (plus `ArgumentException` for a blank query); set `Rank` on every hit.

---

## Requirements

- **.NET 11** or later
- No package dependencies

---

## License

MIT. See the [LICENSE](https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo/blob/main/LICENSE) file.
