# DeepSigma.DataAccess.WebSearch Demo App

A small console app for trying the packages in this repo and seeing how they fit together.
It has one mode per package, so you can watch each piece on its own before running the whole pipeline.

| Mode | Package it demonstrates | Needs a search provider? |
|---|---|---|
| `search <query>` | A search provider ([Searxng](../DeepSigma.DataAccess.WebSearch.Searxng), [Brave](../DeepSigma.DataAccess.WebSearch.Brave), [SerpApi](../DeepSigma.DataAccess.WebSearch.SerpApi), [Serper](../DeepSigma.DataAccess.WebSearch.Serper) or [Tavily](../DeepSigma.DataAccess.WebSearch.Tavily)) through `IWebSearchProvider` | Yes |
| `extract <url>` | [ContentExtraction](../DeepSigma.DataAccess.WebSearch.ContentExtraction): fetch one page and extract its article text | No |
| `pipeline <query>` *(default)* | [Client](../DeepSigma.DataAccess.WebSearch.Client): search → fetch every result in parallel → extract | Yes |

`--provider` chooses the search provider for `search` and `pipeline`:

| `--provider` | Uses | Needs |
|---|---|---|
| `searxng` *(default)* | Local SearXNG | `docker compose up -d` |
| `brave` | Brave Search API | `BRAVE_API_KEY` |
| `serpapi` | SerpApi (serpapi.com) | `SERPAPI_API_KEY` (billed per search) |
| `serper` | Serper (serper.dev) | `SERPER_API_KEY` (credits) |
| `tavily` | Tavily | `TAVILY_API_KEY` (credits) |
| `fallback` | `FallbackSearchProvider`: tries brave → serper → tavily → serpapi → searxng, skipping ones without a key | at least one of the above |
| `merged` | `MergedSearchProvider`: searches all available at once and merges the results | at least one of the above |

The code is meant to be read: [Program.cs](Program.cs) is a single file, and each mode is one short method that uses only that package's public API.

---

## Getting started

### 1. Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/download)
- [Docker](https://docs.docker.com/get-docker/), for the local SearXNG instance (not needed for `extract`)

### 2. Start SearXNG

From the **repo root**:

```shell
docker compose up -d
```

This starts SearXNG at <http://localhost:8080> with JSON output and the Bing engine enabled
(see [`docker-compose.yml`](../../docker-compose.yml) and [`searxng/settings.yml`](../../searxng/settings.yml)).
Give it a few seconds, then check that it answers:

```shell
curl "http://localhost:8080/search?q=test&format=json"
```

### 3. Run the demo

From the **repo root**:

```shell
dotnet run --project src/DeepSigma.DataAccess.WebSearch.DemoApp -- "open source software"
```

Or from this folder, just `dotnet run -- "open source software"`. Leave out the query and you are prompted for one.

---

## Modes

### `search`: a search provider only

```shell
dotnet run -- search "open source software"
```

```text
== search: "open source software"
   IWebSearchProvider 'searxng' -> SearXNG at http://localhost:8080/

 1. Open-source software - Wikipedia
    https://en.wikipedia.org/wiki/Open-source_software
    engine: bing   score: 1.00
    Open-source software offers a range of benefits, but also presents specific risks and challenges. …

 2. What is open source software? - IBM
    https://www.ibm.com/think/topics/open-source
    engine: bing   score: 0.50
    …
```

### `extract`: ContentExtraction only (no SearXNG needed)

```shell
dotnet run -- extract https://en.wikipedia.org/wiki/Web_scraping
```

```text
== extract: https://en.wikipedia.org/wiki/Web_scraping
   ContentExtraction -> HttpWebPageFetcher + SmartReaderContentExtractor

Fetched 248,656 characters of HTML (HTTP 200, text/html).

Web scraping
    URL:       https://en.wikipedia.org/wiki/Web_scraping
    Byline:    Contributors to Wikimedia projects
    Language:  en
    Text:      26,701 characters
    For broader coverage of this topic, see Data scraping. … Web scraping, web harvesting, or web data extraction is …
```

### `pipeline`: Client, end to end (default)

```shell
dotnet run -- "open source software"
```

```text
== pipeline: "open source software"
   Client -> 'searxng' (SearXNG at http://localhost:8080/) -> ContentExtraction, up to 8 pages in parallel

[1] Open-source software
    URL:       https://en.wikipedia.org/wiki/Open-source_software
    Engine:    bing (score 1.00)
    Language:  en
    Text:      69,077 characters
    A screenshot of Debian GNU/Linux running the Cinnamon desktop environment, featuring Firefox …

[2] What Is Open Source Software? | IBM
    URL:       https://www.ibm.com/think/topics/open-source
    Engine:    bing (score 0.50)
    Byline:    Stephanie Susnjara, Ian Smalley
    Language:  en
    Published: 2024-12-23
    Text:      19,167 characters
    …

10 of 10 pages extracted in 2.7s (0 failed).
```

---

## Options and configuration

```text
-p, --provider <name>   searxng (default), brave, serpapi, serper, tavily, fallback or merged
--searxng <url>         SearXNG base URL
-v, --verbose           Show library log output (retries, fallbacks, HTTP calls, per-URL failures)
-h, --help              Show usage
```

API keys come from the `BRAVE_API_KEY`, `SERPAPI_API_KEY`, `SERPER_API_KEY` and `TAVILY_API_KEY` environment
variables (or `Brave__ApiKey`, `SerpApi__ApiKey`, `Serper__ApiKey`, `Tavily__ApiKey`). A provider without a key isn't registered, and `fallback`/`merged` skip it.

```powershell
$env:BRAVE_API_KEY = "<your key>"
dotnet run -- --provider fallback search "open source software"
```

Settings are read in this order, later ones winning:

1. [`appsettings.json`](appsettings.json): default provider, which providers `fallback`/`merged` combine (in order),
   SearXNG address, timeout, user agent, search language, and parallelism
2. Environment variables, using `__` for nesting, e.g. `SearXNG__BaseUri=http://myhost:8888` or `WebSearch__Provider=brave`
3. The `--provider` and `--searxng` options

```json
{
  "WebSearch": { "Provider": "searxng", "Combine": ["brave", "serper", "tavily", "serpapi", "searxng"] },
  "SearXNG": { "BaseUri": "http://localhost:8080", "Timeout": "00:00:10", "UserAgent": "DeepSigma.WebSearch.DemoApp/1.0" },
  "Search":  { "Language": "en", "MaxConcurrency": 8 }
}
```

---

## Troubleshooting

| Symptom | Cause | Fix |
|---|---|---|
| `Could not reach SearXNG at …` / `The search step failed` | SearXNG isn't running, or is on another port | `docker compose up -d` from the repo root, or pass `--searxng <url>` |
| `SearXNG refused the JSON request (HTTP 403)` | JSON output is disabled on that instance | Use this repo's compose file, or add `json` to `search.formats` in the instance's `settings.yml` |
| `SearXNG answered but returned no results` | The search engines SearXNG queries are blocking it (CAPTCHAs, rate limits) | Wait a few minutes, or enable another engine; see [Troubleshooting](../../README.md#troubleshooting) in the root README |
| A result shows `Text: 0 characters` | The page builds its content with JavaScript | Use `PlaywrightWebPageFetcher`; see the [ContentExtraction README](../DeepSigma.DataAccess.WebSearch.ContentExtraction/README.md#javascript-rendered-pages-playwright) |
| `The brave provider needs an API key` | An API provider chosen without its key | Set the key the message names, or use `--provider fallback` |
| `... rejected the API key` | Invalid or expired key | Check the key; the error names the variable to fix |
| `bind: port is already allocated` on `docker compose up` | Something else is using port 8080 | Stop it, or change the host port in `docker-compose.yml` and pass `--searxng http://localhost:<port>` |

Add `--verbose` to any command to see what the libraries are doing.

---

## Using the packages in your own app

The demo references the packages as projects from this repo. In your own app, install them from NuGet:

```shell
dotnet add package DeepSigma.DataAccess.WebSearch.Client             # pipeline
dotnet add package DeepSigma.DataAccess.WebSearch.Searxng       # search
dotnet add package DeepSigma.DataAccess.WebSearch.ContentExtraction  # fetch + extract
```

Each package's README has a copy-paste quick start.
