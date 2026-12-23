// DeepSigma.DataAccess.WebSearch demo.
//
// Shows each package on its own and all of them together:
//   search   <query>  -> a search provider only   (SearXNG via IWebSearchProvider)
//   extract  <url>    -> ContentExtraction only   (fetch + extract one page, no SearXNG needed)
//   pipeline <query>  -> Client                   (search -> fetch -> extract; the default)
//
// Run `dotnet run -- --help` for usage. See README.md in this folder for setup.

using System.Diagnostics;
using System.Text.RegularExpressions;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Client;
using DeepSigma.DataAccess.WebSearch.ContentExtraction.Exceptions;
using DeepSigma.DataAccess.WebSearch.ContentExtraction.Extensions;
using DeepSigma.DataAccess.WebSearch.Searxng;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

// ---------------------------------------------------------------------------
// 1. Command line
// ---------------------------------------------------------------------------
var positional = new List<string>();
string? searxngOverride = null;
bool verbose = false;

for (int i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--help" or "-h" or "help":
            PrintUsage();
            return 0;
        case "--verbose" or "-v":
            verbose = true;
            break;
        case "--searxng":
            if (i + 1 >= args.Length) { PrintError("--searxng needs a URL, e.g. --searxng http://localhost:8080"); return 2; }
            searxngOverride = args[++i];
            break;
        default:
            positional.Add(args[i]);
            break;
    }
}

string mode = "pipeline";
if (positional.Count > 0 && (positional[0] is "pipeline" or "search" or "extract"))
{
    mode = positional[0];
    positional.RemoveAt(0);
}

string? input = positional.Count > 0 ? string.Join(' ', positional) : null;
if (string.IsNullOrWhiteSpace(input))
{
    Console.Write(mode == "extract" ? "Enter a URL to extract: " : "Enter a search query: ");
    input = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(input))
    {
        PrintUsage();
        return 2;
    }
}
input = input.Trim();

// ---------------------------------------------------------------------------
// 2. Configuration: appsettings.json, then environment variables
//    (e.g. SearXNG__BaseUri=http://myhost:8080), then --searxng
// ---------------------------------------------------------------------------
IConfiguration config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: true)
    .AddEnvironmentVariables()
    .Build();

var searxngOptions = new SearxngOptions();
try
{
    config.GetSection("SearXNG").Bind(searxngOptions);
    if (searxngOverride is not null)
        searxngOptions.BaseUri = Uri.TryCreate(searxngOverride, UriKind.Absolute, out var overrideUri)
            ? overrideUri
            : throw new ArgumentException($"'{searxngOverride}' is not a valid absolute URL.");
}
catch (ArgumentException ex)   // SearxngOptions rejects invalid values as they are set
{
    PrintError($"Invalid SearXNG setting: {ex.Message}");
    return 2;
}
searxngOptions.BaseUri ??= new Uri("http://localhost:8080");
searxngOptions.UserAgent ??= "DeepSigma.WebSearch.DemoApp/1.0";

var searchOptions = new WebSearchOptions { Language = config["Search:Language"] ?? "en" };
int maxConcurrency = config.GetValue("Search:MaxConcurrency", WebSearchClient.DefaultMaxConcurrency);

// ---------------------------------------------------------------------------
// 3. Services: one registration call per package
// ---------------------------------------------------------------------------
var services = new ServiceCollection();
services.AddLogging(b => b
    .AddSimpleConsole(o => o.SingleLine = true)
    .SetMinimumLevel(verbose ? LogLevel.Information : LogLevel.None));

services.AddSearxng(searxngOptions);                                                 // Searxng: IWebSearchProvider "searxng"
services.AddWebPageDataExtraction(o => o.UserAgent = searxngOptions.UserAgent!);    // ContentExtraction: IPageFetcher + IContentExtractor
services.AddWebSearchClient();                                                      // Client: WebSearchClient

await using var provider = services.BuildServiceProvider();

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };
CancellationToken ct = cts.Token;

// ---------------------------------------------------------------------------
// 4. Run the selected mode
// ---------------------------------------------------------------------------
try
{
    return mode switch
    {
        "search" => await RunSearchAsync(input),
        "extract" => await RunExtractAsync(input),
        _ => await RunPipelineAsync(input),
    };
}
catch (WebSearchException ex)
{
    PrintSearchError(ex);
    return 1;
}
catch (OperationCanceledException) when (ct.IsCancellationRequested)
{
    Console.WriteLine("Cancelled.");
    return 130;
}

// ===========================================================================
// Mode: search  (a search provider on its own)
// ===========================================================================
async Task<int> RunSearchAsync(string query)
{
    var search = provider.GetRequiredService<IWebSearchProvider>();
    PrintHeader($"search: \"{query}\"", $"IWebSearchProvider '{search.Name}' -> SearXNG at {searxngOptions.BaseUri}");

    IReadOnlyList<SearchHit> hits = await search.SearchAsync(query, searchOptions, ct);
    if (hits.Count == 0)
    {
        PrintNoResultsHint();
        return 1;
    }

    foreach (var hit in hits)
    {
        Console.WriteLine($"{hit.Rank,2}. {hit.Title ?? "(no title)"}");
        Console.WriteLine($"    {hit.Url}");
        Console.WriteLine($"    engine: {hit.Engine}   score: {hit.Score:0.00}");
        if (!string.IsNullOrWhiteSpace(hit.Snippet))
            Console.WriteLine($"    {Truncate(hit.Snippet, 160)}");
        Console.WriteLine();
    }

    Console.WriteLine($"{hits.Count} results.");
    return 0;
}

// ===========================================================================
// Mode: extract  (ContentExtraction package only; no SearXNG needed)
// ===========================================================================
async Task<int> RunExtractAsync(string url)
{
    if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
    {
        PrintError($"'{url}' is not an http(s) URL. Example: extract https://en.wikipedia.org/wiki/Web_scraping");
        return 2;
    }

    PrintHeader($"extract: {url}", "ContentExtraction -> HttpWebPageFetcher + SmartReaderContentExtractor");

    var fetcher = provider.GetRequiredService<IPageFetcher>();
    var extractor = provider.GetRequiredService<IContentExtractor>();

    try
    {
        FetchedPage page = await fetcher.FetchAsync(uri, ct);
        Console.WriteLine($"Fetched {page.Html.Length:N0} characters of HTML (HTTP {(int)page.StatusCode}, {page.ContentType}).");
        Console.WriteLine();

        ExtractedContent content = await extractor.ExtractAsync(page, ct);
        PrintContent(content, hit: null, label: content.Title ?? content.Url.ToString(), excerptLength: 1000);
        return 0;
    }
    catch (WebPageFetchException ex)
    {
        // HTTP errors (e.g. 404), network failures, timeouts, oversized or non-HTML responses.
        PrintError($"Could not fetch the page: {ex.Message}");
        return 1;
    }
}

// ===========================================================================
// Mode: pipeline  (Client package: search -> fetch -> extract)
// ===========================================================================
async Task<int> RunPipelineAsync(string query)
{
    var client = provider.GetRequiredService<WebSearchClient>();
    PrintHeader($"pipeline: \"{query}\"",
        $"Client -> '{client.Provider.Name}' (SearXNG at {searxngOptions.BaseUri}) -> ContentExtraction, up to {maxConcurrency} pages in parallel");

    var stopwatch = Stopwatch.StartNew();
    WebSearchResponse response = await client.SearchAndExtractAsync(query, searchOptions, maxConcurrency, ct);

    if (response.Hits.Count == 0)
    {
        PrintNoResultsHint();
        return 1;
    }

    foreach (PageResult result in response.Pages)
    {
        // PageResult is a union: the compiler checks that both cases are handled.
        switch (result)
        {
            case ExtractedPage page:
                PrintContent(page.Content, page.Hit, $"[{page.Hit.Rank}] {page.Content.Title ?? page.Hit.Title}", excerptLength: 300);
                break;
            case PageFailure failure:
                WriteColored($"[{failure.Hit.Rank}] FAILED  {failure.Hit.Url}", ConsoleColor.Yellow);
                Console.WriteLine($"    {failure.Error.Message}");
                Console.WriteLine();
                break;
        }
    }

    int failed = response.Failed.Count();
    Console.WriteLine($"{response.Pages.Count - failed} of {response.Pages.Count} pages extracted in {stopwatch.Elapsed.TotalSeconds:0.0}s ({failed} failed).");
    return 0;
}

// ===========================================================================
// Output helpers
// ===========================================================================
void PrintContent(ExtractedContent c, SearchHit? hit, string label, int excerptLength)
{
    WriteColored(label, ConsoleColor.Cyan);
    Console.WriteLine($"    URL:       {c.Url}");
    if (hit?.Engine is { } engine)
        Console.WriteLine($"    Engine:    {engine} (score {hit.Score:0.00})");
    if (!string.IsNullOrWhiteSpace(c.Byline))
        Console.WriteLine($"    Byline:    {c.Byline}");
    if (!string.IsNullOrWhiteSpace(c.Language))
        Console.WriteLine($"    Language:  {c.Language}");
    if ((c.PublishedAt ?? hit?.PublishedAt) is { } published)
        Console.WriteLine($"    Published: {published:yyyy-MM-dd}");
    Console.WriteLine($"    Text:      {c.MainText.Length:N0} characters");

    Console.WriteLine(c.HasText
        ? $"    {Truncate(c.MainText, excerptLength)}"
        : "    (No text extracted. The page probably renders with JavaScript; see PlaywrightWebPageFetcher.)");
    Console.WriteLine();
}

// WebSearchException is a closed hierarchy, so this switch covers every failure kind with no default arm.
void PrintSearchError(WebSearchException ex)
{
    PrintError(ex.Message);
    string hint = ex switch
    {
        ProviderUnavailableException => $"Is SearXNG running at {searxngOptions.BaseUri}? Start it from the repo root with: docker compose up -d",
        ProviderConfigurationException => "Use this repo's SearXNG (docker compose up -d), or fix the instance's settings.yml.",
        RateLimitedException limited => $"Wait {(limited.RetryAfter is { } wait ? $"{wait.TotalSeconds:0}s" : "a little")} and try again.",
        AuthenticationFailedException => "Check the provider's credentials.",
        QuotaExceededException => "The provider's quota is used up; wait for it to reset or use another provider.",
        InvalidSearchRequestException => "Check the query and options.",
        ProviderResponseException => "Re-run with --verbose to see the response details.",
    };
    Console.WriteLine($"  {hint}");
}

void PrintNoResultsHint()
{
    PrintError("SearXNG answered but returned no results.");
    Console.WriteLine("  Its upstream engines are probably blocking automated requests (CAPTCHAs / rate limits).");
    Console.WriteLine("  Wait a few minutes, or enable another engine in searxng/settings.yml. See Troubleshooting in the root README.");
}

static void PrintHeader(string title, string detail)
{
    WriteColored($"== {title}", ConsoleColor.Green);
    Console.WriteLine($"   {detail}");
    Console.WriteLine();
}

static void PrintError(string message) => WriteColored($"Error: {message}", ConsoleColor.Red, Console.Error);

static void WriteColored(string text, ConsoleColor color, TextWriter? writer = null)
{
    var previous = Console.ForegroundColor;
    Console.ForegroundColor = color;
    (writer ?? Console.Out).WriteLine(text);
    Console.ForegroundColor = previous;
}

static string Truncate(string text, int max)
{
    string collapsed = Regex.Replace(text, @"\s+", " ").Trim();
    return collapsed.Length <= max ? collapsed : collapsed[..max] + "…";
}

static void PrintUsage()
{
    Console.WriteLine("""
        DeepSigma.DataAccess.WebSearch demo

        Usage:
          dotnet run -- [mode] <query-or-url> [options]

        Modes:
          pipeline <query>   Search, fetch and extract every result (Client package). Default.
          search   <query>   Search only; list result URLs (Searxng package via IWebSearchProvider).
          extract  <url>     Fetch and extract a single page (ContentExtraction package).
                             Needs no SearXNG.

        Options:
          --searxng <url>    SearXNG base URL (default: appsettings.json, then http://localhost:8080)
          -v, --verbose      Show library log output
          -h, --help         Show this help

        Examples:
          dotnet run -- "open source software"
          dotnet run -- search "dotnet 11 release"
          dotnet run -- extract https://en.wikipedia.org/wiki/Web_scraping

        If no query is given, you are prompted for one.
        """);
}
