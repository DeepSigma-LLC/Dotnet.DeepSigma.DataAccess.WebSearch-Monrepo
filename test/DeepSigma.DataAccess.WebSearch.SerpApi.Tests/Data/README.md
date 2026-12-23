# SerpApi test fixtures

These fixtures were **built from SerpApi's documented example responses** (serpapi.com Search API, Organic
Results, Knowledge Graph, Related Questions, Account API and Locations API pages, checked 2026-12-23), not
captured from live calls: no `SERPAPI_API_KEY` was available when they were written. Long values (base64
thumbnails, tracking URLs) were shortened, and the `api_key`/`account_email` values are placeholders.

To replace them with real captures, set `SERPAPI_API_KEY` and save the raw bodies through
`SerpApiOptions.JsonLogger` (each uncached search costs one credit; the Account and Locations APIs are free).
The tests assert structure and stable facts, so real captures should pass unchanged.

| File | Source |
|---|---|
| `Search/google_coffee.json` | Google engine, `q=Coffee` (organic results, answer box, knowledge graph, related questions, pagination) |
| `Search/google_no_results.json` | Google engine, a query with no results (HTTP 200 with the "hasn't returned any results" `error`) |
| `Search/bing_coffee.json` | Bing engine, minimal shape (metadata + organic results) |
| `Account/account.json` | Account API |
| `Locations/locations_austin.json` | Locations API, `q=Austin&limit=3` |
