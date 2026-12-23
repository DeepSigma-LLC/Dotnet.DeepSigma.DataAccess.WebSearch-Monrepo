# DeepSigma.DataAccess.WebSearch.Brave.Tests

Tests for the Brave Search package. Nothing here needs a network connection or an API key except `LiveTest`.

```powershell
dotnet test --project test/DeepSigma.DataAccess.WebSearch.Brave.Tests
```

Skip the live test explicitly:

```powershell
dotnet test --project test/DeepSigma.DataAccess.WebSearch.Brave.Tests --filter-not-trait "Category=Live"
```

Run only the live test (one billed Brave request). Set the key first:

```powershell
$env:BRAVE_API_KEY = "<your key>"
```

```powershell
dotnet test --project test/DeepSigma.DataAccess.WebSearch.Brave.Tests --filter-trait "Category=Live"
```

## What is covered

| File | Covers |
|---|---|
| `ErrorMappingTests.cs` | Brave error code and HTTP status → shared `WebSearchException` subtype, `RetryAfter` from `X-RateLimit-Reset`, network failure, timeout, bad and empty JSON, the response guard |
| `BraveSearchAPITests.cs` | URL, query string and headers (`X-Subscription-Token`, `Api-Version`, `User-Agent`) for every endpoint; argument checks |
| `BraveSearchProviderTests.cs` | Shared `WebSearchOptions` → Brave query string, and Brave web results → `SearchHit` |
| `WireCodeTests.cs` | Enum → wire-code extension members |
| `OptionsTests.cs` | `BraveOptions` and parameter-record validation |
| `ConverterAndDateTests.cs` | The number-or-string `views` converter, and best-effort `page_age` / `age` parsing |
| `DependencyInjectionTests.cs` | `AddBraveSearch` registrations and startup validation |
| `FixtureParsingTests.cs` | Parsing the saved responses under `Data/` |
| `LiveTest.cs` | One real web search; skipped when `BRAVE_API_KEY` is unset |

## About the fixtures in `Data/`

The fixtures were **built by hand from the response shapes in Brave's API documentation**
(<https://api-dashboard.search.brave.com/app/documentation> and its OpenAPI spec), because no `BRAVE_API_KEY` was
available when they were written. Field names and types follow the documented schemas. The values are made up.

When you have a key, replace them with real captured responses: call each endpoint once with
`BraveOptions.JsonLogger` set to write the raw body to the matching file (`Web/web_search.json`,
`News/news_search.json`, `Videos/video_search.json`, `Images/image_search.json`, `Suggest/suggest.json`,
`Spellcheck/spellcheck.json`). The parsing tests assert structure and stable facts, so most of them survive
re-capture. A few check fixture-specific values (for example the `"1,234"` string view count) and may need updating.
