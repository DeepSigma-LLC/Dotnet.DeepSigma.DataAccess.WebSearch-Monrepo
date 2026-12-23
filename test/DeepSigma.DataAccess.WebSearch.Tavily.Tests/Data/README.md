# Tavily test fixtures

These fixtures were **built from Tavily's documented examples** (docs.tavily.com API reference and its OpenAPI
spec for Search, Extract, Crawl, Map and Usage, checked 2026-12-23), not captured from live calls: no
`TAVILY_API_KEY` was available when they were written. The docs give per-field example values rather than whole
response bodies (Extract's `partialSuccess` example is the exception), so each file assembles those values into
the documented shape. Long page contents were shortened.

Two documented quirks are covered on purpose: `search_messi.json` has `response_time` as a string (as in the
docs' example) and images as `{url, description}` objects; `search_news.json` has images as plain URL strings
(Tavily's shape when `include_image_descriptions` is off) and RFC 1123 `published_date` values.

To replace them with real captures, set `TAVILY_API_KEY` and save the raw bodies through
`TavilyOptions.JsonLogger` (a basic search costs 1 credit, an advanced one 2; Extract 1 credit per 5 URLs; Map
1 per 10 pages; Crawl Map + Extract cost; Usage is free). The tests assert structure and stable facts, so real
captures should pass unchanged.

| File | Source |
|---|---|
| `Search/search_messi.json` | `POST /search`, `query="Who is Leo Messi?"`, `include_answer`, `include_raw_content`, `include_images` + descriptions, `include_favicon`, `auto_parameters`, `include_usage` |
| `Search/search_news.json` | `POST /search`, `topic="news"`, `include_images` (no descriptions) |
| `Search/search_no_results.json` | `POST /search` with no matches |
| `Extract/extract_partial.json` | `POST /extract`, one URL failing (`partialSuccess` example plus a second result) |
| `Crawl/crawl_docs.json` | `POST /crawl`, `url="docs.tavily.com"` |
| `Map/map_docs.json` | `POST /map`, `url="docs.tavily.com"` |
| `Usage/usage.json` | `GET /usage` |
