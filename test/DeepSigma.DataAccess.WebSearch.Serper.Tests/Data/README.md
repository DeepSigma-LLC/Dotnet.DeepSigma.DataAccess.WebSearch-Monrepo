# Serper test fixtures

These fixtures were **built from Serper's published sample responses** (the live demo panels on serper.dev, checked
2026-12-23), not captured from live calls: no `SERPER_API_KEY` was available when they were written, and the Serper
docs/playground require signing in. Some fields (`answerBox`, `topStories`, `searchParameters`, `credits`, the
autocomplete `suggestions` shape) follow widely used open-source Serper clients rather than an official page. Long
values (base64 thumbnails, tracking URLs) were shortened and some entries are made up but follow the documented shape.

To replace them with real captures, set `SERPER_API_KEY` and save the raw bodies through `SerperOptions.JsonLogger`
(each request costs at least one credit). The tests assert structure and stable facts, so real captures should pass
unchanged.

| File | Source |
|---|---|
| `Search/search_apple.json` | `/search`, `q=apple inc` (knowledge graph, answer box, organic, top stories, people also ask, related searches) |
| `Search/search_no_results.json` | `/search` with nothing found (empty `organic`) |
| `News/news_apple.json` | `/news` |
| `Images/images_apple.json` | `/images` |
| `Videos/videos_apple.json` | `/videos` |
| `Places/places_coffee.json` | `/places` with a `location` (one `cid` as a number, to exercise the flexible reader) |
| `Shopping/shopping_headphones.json` | `/shopping` (`offers`/`productId` as both strings and numbers) |
| `Scholar/scholar_transformers.json` | `/scholar` |
| `Autocomplete/autocomplete_apple.json` | `/autocomplete` |

The error shape `{"message":"Unauthorized.","statusCode":403}` used in the error tests was observed live (HTTP 403
for an invalid or missing key).
