# DeepSigma.DataAccess.WebSearch

[![.NET](https://img.shields.io/badge/.NET-11.0-512BD4)](https://dotnet.microsoft.com)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

A .NET monorepo of NuGet packages that turn a **search query into clean, structured web page content**.
Search for URLs (via a self-hosted [SearXNG](https://docs.searxng.org/) instance), fetch each page's HTML in
parallel, and extract the title, byline, publish date, language and main text — each step behind a
small interface so you can swap in your own implementation.

---

## Packages

| Package | NuGet | What it does |
|---|---|---|
| [**Abstraction**](src/DeepSigma.DataAccess.WebSearch.Abstraction) | [![NuGet](https://img.shields.io/nuget/v/DeepSigma.DataAccess.WebSearch.Abstraction)](https://www.nuget.org/packages/DeepSigma.DataAccess.WebSearch.Abstraction) | Interfaces (`IUrlRetriever<T>`, `IHtmlRetriever`, `IContentExtractor`) and shared response models. No dependencies. |
| [**UrlRetriever**](src/DeepSigma.DataAccess.WebSearch.UrlRetriever) | [![NuGet](https://img.shields.io/nuget/v/DeepSigma.DataAccess.WebSearch.UrlRetriever)](https://www.nuget.org/packages/DeepSigma.DataAccess.WebSearch.UrlRetriever) | Typed, resilient SearXNG client that implements `IUrlRetriever<SearchRequestOptions>`. |
| [**ContentExtraction**](src/DeepSigma.DataAccess.WebSearch.ContentExtraction) | [![NuGet](https://img.shields.io/nuget/v/DeepSigma.DataAccess.WebSearch.ContentExtraction)](https://www.nuget.org/packages/DeepSigma.DataAccess.WebSearch.ContentExtraction) | HTML fetchers (HTTP, headless Playwright) and content extractors (SmartReader, AngleSharp). |
| [**Client**](src/DeepSigma.DataAccess.WebSearch.Client) | [![NuGet](https://img.shields.io/nuget/v/DeepSigma.DataAccess.WebSearch.Client)](https://www.nuget.org/packages/DeepSigma.DataAccess.WebSearch.Client) | `WebSearchClient<T>` orchestrator: search → fetch → extract in one call. |

Each package folder has its own README with full API docs; that README is also what ships on NuGet.

## How it fits together

```mermaid
flowchart LR
    App["Your app"] --> Client["Client<br/>WebSearchClient&lt;T&gt;"]
    Client -->|IUrlRetriever| Url["UrlRetriever<br/>SearxngClient"]
    Client -->|IHtmlRetriever| Fetch["ContentExtraction<br/>HttpWebPageFetcher / PlaywrightWebPageFetcher"]
    Client -->|IContentExtractor| Extract["ContentExtraction<br/>SmartReader / AngleSharp extractors"]
    Url --> SearXNG[("SearXNG<br/>localhost:8080")]
    Url -.implements.-> Abs["Abstraction"]
    Fetch -.implements.-> Abs
    Extract -.implements.-> Abs
    Client -.depends on.-> Abs
```

`Client` depends only on `Abstraction`; `UrlRetriever` and `ContentExtraction` are the default implementations.

## Quick start

```shell
dotnet add package DeepSigma.DataAccess.WebSearch.Client
dotnet add package DeepSigma.DataAccess.WebSearch.UrlRetriever
dotnet add package DeepSigma.DataAccess.WebSearch.ContentExtraction
```

```csharp
using DeepSigma.DataAccess.WebSearch.Client;
using DeepSigma.DataAccess.WebSearch.ContentExtraction.Extensions;
using DeepSigma.DataAccess.WebSearch.UrlRetriever;
using DeepSigma.DataAccess.WebSearch.UrlRetriever.Models;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddLogging();
services.AddSearxngClient(new SearxngOptions { BaseUri = new Uri("http://localhost:8080") });
services.AddWebPageDataExtraction();
services.AddWebSearchClient<SearchRequestOptions>();

await using var provider = services.BuildServiceProvider();
var client = provider.GetRequiredService<WebSearchClient<SearchRequestOptions>>();

var results = await client.SearchAndExtract("climate change research", new SearchRequestOptions { Language = "en" });
foreach (var r in results ?? [])
    Console.WriteLine($"{r.Title} — {r.SourceUrlRetrival.Url}");
```

You need a running SearXNG instance with JSON output enabled; see [Running SearXNG locally](#running-searxng-locally).

---

## Repository layout

```
├── DeepSigma.DataAccess.WebSearch.slnx   # single solution for every project
├── Directory.Build.props                 # shared settings (TFM, nullable, authors, license, repo URL)
├── Directory.Packages.props              # central NuGet package versions
├── global.json                           # pinned .NET SDK
├── nuget.config                          # package sources (nuget.org only)
├── docker-compose.yml                    # local SearXNG on http://localhost:8080
├── searxng/settings.yml                  # SearXNG overrides (JSON format enabled)
├── assets/DeepSigma.png                  # package icon shared by every package
├── docs/images/                          # images used by the READMEs
├── src/
│   ├── Directory.Build.props             # packaging settings (icon, README, XML docs)
│   ├── DeepSigma.DataAccess.WebSearch.Abstraction/
│   ├── DeepSigma.DataAccess.WebSearch.UrlRetriever/
│   ├── DeepSigma.DataAccess.WebSearch.ContentExtraction/
│   ├── DeepSigma.DataAccess.WebSearch.Client/
│   └── DeepSigma.DataAccess.WebSearch.DemoApp/   # console demo (not packaged)
└── test/
    ├── Directory.Build.props             # shared test packages (xUnit v3, coverlet)
    ├── DeepSigma.DataAccess.WebSearch.Abstraction.Tests/
    ├── DeepSigma.DataAccess.WebSearch.UrlRetriever.Tests/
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

SearXNG is then available at <http://localhost:8080>. The secret key comes from the `SEARXNG_SECRET`
environment variable and falls back to a local-only placeholder.

### Live tests

The `UrlRetriever` live tests hit the local SearXNG instance and skip automatically when it is not running:

```shell
dotnet test --filter-trait "Category=Live"
```

### Demo app

With SearXNG running, the console demo runs the full search → fetch → extract pipeline:

```shell
dotnet run --project src/DeepSigma.DataAccess.WebSearch.DemoApp
```

`PlaywrightWebPageFetcher` additionally needs Chromium installed; see the
[ContentExtraction README](src/DeepSigma.DataAccess.WebSearch.ContentExtraction#playwright-setup).

## Packaging

Each package keeps its own `<Version>` in its `.csproj`. To build the NuGet packages:

```shell
dotnet pack -c Release -o artifacts
```

Every package includes the shared icon and the README from its own folder.

## License

[MIT](LICENSE) © DeepSigma LLC
