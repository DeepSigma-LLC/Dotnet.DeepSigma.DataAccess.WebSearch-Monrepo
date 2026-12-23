# DeepSigma.DataAccess.WebSearch

[![.NET](https://img.shields.io/badge/.NET-11.0-512BD4)](https://dotnet.microsoft.com)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

A .NET monorepo of NuGet packages that turn a **search query into clean, structured web page content**.
Search for URLs (via a self-hosted [SearXNG](https://docs.searxng.org/) instance), fetch each page's HTML in
parallel, and extract the title, byline, publish date, language and main text — each step behind a
small interface so you can swap in your own implementation.

## Try it in two minutes

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download) and [Docker](https://docs.docker.com/get-docker/).

```shell
git clone https://github.com/DeepSigma-LLC/Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo.git
cd Dotnet.DeepSigma.DataAccess.WebSearch-Monrepo
docker compose up -d                                                         # local SearXNG on :8080
dotnet run --project src/DeepSigma.DataAccess.WebSearch.DemoApp -- "open source software"
```

The [demo app](src/DeepSigma.DataAccess.WebSearch.DemoApp) also has `search` and `extract` modes that use one package at a time.

---

## Packages

| Package | NuGet | What it does |
|---|---|---|
| [**Abstraction**](src/DeepSigma.DataAccess.WebSearch.Abstraction) | [![NuGet](https://img.shields.io/nuget/v/DeepSigma.DataAccess.WebSearch.Abstraction)](https://www.nuget.org/packages/DeepSigma.DataAccess.WebSearch.Abstraction) | Interfaces (`IWebSearchProvider`, `IPageFetcher`, `IContentExtractor`), shared models and options, and the error family every provider uses. No dependencies. |
| [**Searxng**](src/DeepSigma.DataAccess.WebSearch.Searxng) | [![NuGet](https://img.shields.io/nuget/v/DeepSigma.DataAccess.WebSearch.Searxng)](https://www.nuget.org/packages/DeepSigma.DataAccess.WebSearch.Searxng) | Typed SearXNG client plus an `IWebSearchProvider` adapter. (Formerly `UrlRetriever`.) |
| [**Brave**](src/DeepSigma.DataAccess.WebSearch.Brave) | [![NuGet](https://img.shields.io/nuget/v/DeepSigma.DataAccess.WebSearch.Brave)](https://www.nuget.org/packages/DeepSigma.DataAccess.WebSearch.Brave) | Typed Brave Search API client (web, news, videos, images, suggest, spellcheck) plus an `IWebSearchProvider` adapter. |
| [**SerpApi**](src/DeepSigma.DataAccess.WebSearch.SerpApi) | [![NuGet](https://img.shields.io/nuget/v/DeepSigma.DataAccess.WebSearch.SerpApi)](https://www.nuget.org/packages/DeepSigma.DataAccess.WebSearch.SerpApi) | Typed SerpApi client (Google and other engines, account, locations) plus an `IWebSearchProvider` adapter. |
| [**Serper**](src/DeepSigma.DataAccess.WebSearch.Serper) | [![NuGet](https://img.shields.io/nuget/v/DeepSigma.DataAccess.WebSearch.Serper)](https://www.nuget.org/packages/DeepSigma.DataAccess.WebSearch.Serper) | Typed Serper (serper.dev) client for Google search, news, images, videos and more, plus an `IWebSearchProvider` adapter. Not the same service as SerpApi. |
| [**Tavily**](src/DeepSigma.DataAccess.WebSearch.Tavily) | [![NuGet](https://img.shields.io/nuget/v/DeepSigma.DataAccess.WebSearch.Tavily)](https://www.nuget.org/packages/DeepSigma.DataAccess.WebSearch.Tavily) | Typed Tavily client (search, extract, crawl, map, usage), built for AI agents and RAG, plus an `IWebSearchProvider` adapter. |
| [**ContentExtraction**](src/DeepSigma.DataAccess.WebSearch.ContentExtraction) | [![NuGet](https://img.shields.io/nuget/v/DeepSigma.DataAccess.WebSearch.ContentExtraction)](https://www.nuget.org/packages/DeepSigma.DataAccess.WebSearch.ContentExtraction) | HTML fetchers (HTTP, headless Playwright) and content extractors (SmartReader, AngleSharp). |
| [**Client**](src/DeepSigma.DataAccess.WebSearch.Client) | [![NuGet](https://img.shields.io/nuget/v/DeepSigma.DataAccess.WebSearch.Client)](https://www.nuget.org/packages/DeepSigma.DataAccess.WebSearch.Client) | `WebSearchClient`: search → fetch → extract in one call, with any provider. Plus `FallbackSearchProvider` and `MergedSearchProvider` for combining providers. |

Each package works on its own. Its README (also what ships on NuGet) starts with a **Getting Started** section:
prerequisites, install, and a quick start you can paste into a console app, followed by the full API docs.
Only `Searxng` needs a running SearXNG instance; `Brave`, `SerpApi`, `Serper` and `Tavily` need an API key.

## Search providers

All five implement `IWebSearchProvider` and accept the same `WebSearchOptions`, so they are interchangeable;
combine them with `FallbackSearchProvider` (first useful answer) or `MergedSearchProvider` (all at once, de-duplicated).

| | SearXNG | Brave | SerpApi | Serper | Tavily |
|---|---|---|---|---|---|
| Package | `Searxng` | `Brave` | `SerpApi` | `Serper` | `Tavily` |
| What it is | Self-hosted metasearch (queries Bing, DuckDuckGo, ... for you) | Brave's own web index | Google and other engines' results (serpapi.com) | Google results (serper.dev) | Search built for AI agents/RAG, with relevance scores and optional answers |
| Needs | A SearXNG instance (`docker compose up -d`) | `BRAVE_API_KEY` | `SERPAPI_API_KEY` | `SERPER_API_KEY` | `TAVILY_API_KEY` |
| Cost | Free | Paid per request; monthly free credit | Per search; free plan 250/month | Prepaid credits; 2,500 free to start | Credits; free plan 1,000/month |
| Reliability | Upstream engines may CAPTCHA or rate-limit you | High | High | High | High |
| `Page` | `pageno` | `offset` (max 10 pages) | `start` | `page` | No paging (page 1 only) |
| `ResultsPerPage` | Not supported | `count` (max 20) | `num` | `num` (10/20/30/40/50/100) | `max_results` (max 20) |
| `Language` / `Country` | `language` (`en-US`) | `search_lang` / `country` | `hl` / `gl` | `hl` / `gl` | `language` (boost) / `country` |
| `SafeSearch` | 0 / 1 / 2 | off / moderate / strict | off / active | Not supported | off / on |
| `TimeRange` | `time_range` | `freshness` | `tbs=qdr:*` (Google only) | `tbs=qdr:*` | `time_range` |
| Provider extras | `SearxngSearchOptions` (engines, categories) | `BraveSearchOptions` | `SerpApiSearchOptions` (engine, location, device) | `SerperSearchOptions` | `TavilySearchOptions` (depth, topic, domains, answer) |
| DI | `AddSearxng(...)` → `"searxng"` | `AddBraveSearch(...)` → `"brave"` | `AddSerpApi(...)` → `"serpapi"` | `AddSerper(...)` → `"serper"` | `AddTavily(...)` → `"tavily"` |

Pricing changes; check each provider's pricing page. Each package's README has the full mapping and error details.

```csharp
services.AddSearxng(o => o.BaseUri = new Uri("http://localhost:8080"));
services.AddBraveSearch(o => o.ApiKey = Environment.GetEnvironmentVariable("BRAVE_API_KEY"));
services.AddSerpApi(o => o.ApiKey = Environment.GetEnvironmentVariable("SERPAPI_API_KEY"));
services.AddSerper(o => o.ApiKey = Environment.GetEnvironmentVariable("SERPER_API_KEY"));
services.AddTavily(o => o.ApiKey = Environment.GetEnvironmentVariable("TAVILY_API_KEY"));

services.UseWebSearchProvider("brave");                                  // pick one by name, e.g. from configuration
// services.AddFallbackSearchProvider("brave", "serper", "searxng");    // or try them in order
// services.AddMergedSearchProvider("brave", "tavily", "searxng");      // or search them all and merge
```

## How it fits together

```mermaid
flowchart LR
    App["Your app"] --> Client["Client<br/>WebSearchClient"]
    Client -->|IWebSearchProvider| Url["Searxng / Brave / SerpApi / Serper / Tavily<br/>or Fallback / Merged"]
    Client -->|IPageFetcher| Fetch["ContentExtraction<br/>HttpWebPageFetcher / PlaywrightWebPageFetcher"]
    Client -->|IContentExtractor| Extract["ContentExtraction<br/>SmartReader / AngleSharp extractors"]
    Url -.implements.-> Abs["Abstraction"]
    Fetch -.implements.-> Abs
    Extract -.implements.-> Abs
    Client -.depends on.-> Abs
```

`Client` depends only on `Abstraction`. Any `IWebSearchProvider` works; `FallbackSearchProvider` and
`MergedSearchProvider` combine several.

## Quick start

```shell
dotnet add package DeepSigma.DataAccess.WebSearch.Client
dotnet add package DeepSigma.DataAccess.WebSearch.Searxng
dotnet add package DeepSigma.DataAccess.WebSearch.ContentExtraction
```

```csharp
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Client;
using DeepSigma.DataAccess.WebSearch.ContentExtraction.Extensions;
using DeepSigma.DataAccess.WebSearch.Searxng;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddLogging();
services.AddSearxng(o => o.BaseUri = new Uri("http://localhost:8080"));
services.AddWebPageDataExtraction();
services.AddWebSearchClient();

await using var provider = services.BuildServiceProvider();
var client = provider.GetRequiredService<WebSearchClient>();

WebSearchResponse response = await client.SearchAndExtractAsync("climate change research", new WebSearchOptions { Language = "en" });
foreach (ExtractedPage page in response.Extracted)
    Console.WriteLine($"{page.Content.Title} — {page.Hit.Url}");
```

You need a running SearXNG instance with JSON output enabled; see [Running SearXNG locally](#running-searxng-locally).

---

## Repository layout

```
├── DeepSigma.DataAccess.WebSearch.slnx   # single solution for every project
├── Directory.Build.props                 # shared settings (TFM, nullable, authors, license, repo URL)
├── Directory.Packages.props              # central NuGet package versions
├── global.json                           # pinned .NET SDK
├── nuget.config                          # package sources (nuget.org + DeepSigma GitHub feed)
├── docker-compose.yml                    # local SearXNG on http://localhost:8080
├── searxng/settings.yml                  # SearXNG overrides (JSON format enabled)
├── assets/DeepSigma.png                  # package icon shared by every package
├── docs/images/                          # images used by the READMEs
├── src/
│   ├── Directory.Build.props             # packaging settings (icon, README, XML docs)
│   ├── DeepSigma.DataAccess.WebSearch.Abstraction/
│   ├── DeepSigma.DataAccess.WebSearch.Searxng/
│   ├── DeepSigma.DataAccess.WebSearch.Brave/
│   ├── DeepSigma.DataAccess.WebSearch.SerpApi/
│   ├── DeepSigma.DataAccess.WebSearch.Serper/
│   ├── DeepSigma.DataAccess.WebSearch.Tavily/
│   ├── DeepSigma.DataAccess.WebSearch.ContentExtraction/
│   ├── DeepSigma.DataAccess.WebSearch.Client/
│   └── DeepSigma.DataAccess.WebSearch.DemoApp/   # console demo (not packaged)
└── test/
    ├── Directory.Build.props             # shared test packages (xUnit v3, coverlet)
    ├── DeepSigma.DataAccess.WebSearch.Abstraction.Tests/
    ├── DeepSigma.DataAccess.WebSearch.Searxng.Tests/
    ├── DeepSigma.DataAccess.WebSearch.Brave.Tests/
    ├── DeepSigma.DataAccess.WebSearch.SerpApi.Tests/
    ├── DeepSigma.DataAccess.WebSearch.Serper.Tests/
    ├── DeepSigma.DataAccess.WebSearch.Tavily.Tests/
    ├── DeepSigma.DataAccess.WebSearch.ContentExtraction.Tests/
    └── DeepSigma.DataAccess.WebSearch.Client.Tests/
```

Projects inside the repo reference each other with `ProjectReference`, so a change to `Abstraction` is picked
up immediately by every other project. `dotnet pack` turns those references into normal NuGet dependencies.

## Building and testing

Requires the .NET 11 SDK (see `global.json`).

```shell
dotnet build
dotnet test --filter-not-trait "Category=Live"
```

### Running SearXNG locally

The SearXNG Docker image ships with JSON output disabled, which makes API calls fail with HTTP 403.
The compose file in the repo root mounts [`searxng/settings.yml`](searxng/settings.yml), which turns it on:

```shell
docker compose up -d
```

SearXNG is then available at <http://localhost:8080>, with JSON output and the Bing engine enabled.
The secret key comes from the `SEARXNG_SECRET` environment variable and falls back to a local-only placeholder.
Stop it with `docker compose down`.

### Live tests

Live tests call the real services and skip automatically when they can't: the `Searxng` one needs the local
SearXNG instance; the API-based ones need their key (`BRAVE_API_KEY`, `SERPAPI_API_KEY`, `SERPER_API_KEY`,
`TAVILY_API_KEY`), and each live call spends credits:

```shell
dotnet test --filter-trait "Category=Live"
```

### Demo app

```shell
dotnet run --project src/DeepSigma.DataAccess.WebSearch.DemoApp -- "open source software"          # Client pipeline
dotnet run --project src/DeepSigma.DataAccess.WebSearch.DemoApp -- search "open source software"   # search provider only
dotnet run --project src/DeepSigma.DataAccess.WebSearch.DemoApp -- --provider brave "open source software"  # needs BRAVE_API_KEY
dotnet run --project src/DeepSigma.DataAccess.WebSearch.DemoApp -- --provider fallback "open source software"  # brave -> serper -> tavily -> serpapi -> searxng
dotnet run --project src/DeepSigma.DataAccess.WebSearch.DemoApp -- extract https://en.wikipedia.org/wiki/Web_scraping  # ContentExtraction only
```

See the [demo README](src/DeepSigma.DataAccess.WebSearch.DemoApp) for sample output, configuration, and options.

## Troubleshooting

| Symptom | Cause | Fix |
|---|---|---|
| `ProviderUnavailableException`, or the demo says it can't reach SearXNG | SearXNG isn't running, or is on a different port | `docker compose up -d` from the repo root; check `docker ps` |
| `ProviderConfigurationException` / HTTP 403 | JSON output is disabled on the instance (the image default) | Use this repo's compose file, or add `json` to `search.formats` in the instance's `settings.yml` |
| Searches succeed but return **0 results** | SearXNG has no index of its own; it forwards queries to public engines, which sometimes block automated traffic (CAPTCHAs, `too many requests`, `access denied`) | See below |
| `port is already allocated` on `docker compose up` | Something else (often another SearXNG) is using port 8080 | Stop it, or change the host port in `docker-compose.yml` and point your `BaseUri` / `--searxng` at it |
| An extracted page has little or no text | The page renders its content with JavaScript | Use `PlaywrightWebPageFetcher`; see [Playwright setup](src/DeepSigma.DataAccess.WebSearch.ContentExtraction#playwright-setup) |
| Live tests fail with "Collection was empty" | Same as 0 results: the engines are blocking requests | See below |

**Diagnosing empty results.** Ask SearXNG directly and look at `unresponsive_engines`:

```shell
curl "http://localhost:8080/search?q=test&format=json"
```

Engines listed there with `CAPTCHA`, `Suspended` or `access denied` are blocking your IP, usually for anywhere from
a few minutes to an hour. In our testing Bing was the most reliable for automated use, which is why
[`searxng/settings.yml`](searxng/settings.yml) turns it on. To test an engine on its own, add `&engines=<name>` to the URL.
To turn more on, add them under `engines:` in `searxng/settings.yml` with `disabled: false`, then restart with
`docker compose restart`. In code, `new SearxngSearchOptions { Engines = ["bing"] }` limits a single search to specific engines, and a
`FallbackSearchProvider` can fall back to another provider when SearXNG comes back empty.

## Packaging

Each package keeps its own `<Version>` in its `.csproj`. To build the NuGet packages:

```shell
dotnet pack -c Release -o artifacts
```

Every package includes the shared icon and the README from its own folder.

## License

[MIT](LICENSE) © DeepSigma LLC
