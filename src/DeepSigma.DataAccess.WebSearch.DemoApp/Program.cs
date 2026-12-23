// DeepSigma.DataAccess.WebSearch demo.
//
// Shows each package on its own and all of them together:
//   search   <query>  -> UrlRetriever only        (SearXNG search results)
//   extract  <url>    -> ContentExtraction only   (fetch + extract one page, no SearXNG needed)
//   pipeline <query>  -> Client                   (search -> fetch -> extract; the default)
//
// Run `dotnet run -- --help` for usage. See README.md in this folder for setup.

using System.Diagnostics;
using System.Text.RegularExpressions;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Abstraction.Model;
using DeepSigma.DataAccess.WebSearch.Client;
using DeepSigma.DataAccess.WebSearch.ContentExtraction.Exceptions;
using DeepSigma.DataAccess.WebSearch.ContentExtraction.Extensions;
using DeepSigma.DataAccess.WebSearch.UrlRetriever;
using DeepSigma.DataAccess.WebSearch.UrlRetriever.Exceptions;
using DeepSigma.DataAccess.WebSearch.UrlRetriever.Models;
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
config.GetSection("SearXNG").Bind(searxngOptions);
if (searxngOverride is not null)
{
    if (!Uri.TryCreate(searxngOverride, UriKind.Absolute, out var overrideUri))
    {
        PrintError($"'{searxngOverride}' is not a valid absolute URL.");
        return 2;
    }
    searxngOptions.BaseUri = overrideUri;
}
searxngOptions.BaseUri ??= new Uri("http://localhost:8080");
searxngOptions.UserAgent ??= "DeepSigma.WebSearch.DemoApp/1.0";

string language = config["Search:Language"] ?? "en";
int maxConcurrency = config.GetValue("Search:MaxConcurrency", 8);

// ---------------------------------------------------------------------------
// 3. Services: one registration call per package
// ---------------------------------------------------------------------------
var services = new ServiceCollection();
services.AddLogging(b => b
    .AddSimpleConsole(o => o.SingleLine = true)
    .SetMinimumLevel(verbose ? LogLevel.Information : LogLevel.None));

services.AddSearxngClient(searxngOptions);                                          // UrlRetriever
services.AddWebPageDataExtraction(o => o.UserAgent = searxngOptions.UserAgent!);    // ContentExtraction
services.AddWebSearchClient<SearchRequestOptions>();                                // Client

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
catch (OperationCanceledException) when (ct.IsCancellationRequested)
{
    Console.WriteLine("Cancelled.");
    return 130;
}

// ===========================================================================
// Mode: search  (UrlRetriever package only)
// ===========================================================================
async Task<int> RunSearchAsync(string query)
{
    PrintHeader($"search: \"{query}\"", $"UrlRetriever -> SearXNG at {searxngOptions.BaseUri}");

    var retriever = provider.GetRequiredService<IUrlRetriever<SearchRequestOptions>>();
    try
    {
        List<ResponseUrlRetrival> results =
            await retriever.SearchAsync(query, new SearchRequestOptions(Language: language), ct);

        if (results.Count == 0)
        {
            PrintNoResultsHint();
            return 1;
        }

        for (int i = 0; i < results.Count; i++)
        {
            var r = results[i];
            Console.WriteLine($"{i + 1,2}. {r.Title ?? "(no title)"}");
            Console.WriteLine($"    {r.Url}");
            Console.WriteLine($"    engine: {r.SearchEngine}   score: {r.EngineRelevanceScore:0.00}");
            if (!string.IsNullOrWhiteSpace(r.Snippet))
                Console.WriteLine($"    {Truncate(r.Snippet, 160)}");
            Console.WriteLine();
        }

        Console.WriteLine($"{results.Count} results.");
        return 0;
    }
    catch (SearxngException ex)
    {
        PrintSearxngError(ex);
        return 1;
    }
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

    var fetcher = provider.GetRequiredService<IHtmlRetriever>();
    var extractor = provider.GetRequiredService<IContentExtractor>();

    // Wrap the URL in the same record a search would return.
    var urlInfo = new ResponseUrlRetrival(
        Url: uri.ToString(), Title: null, Snippet: null,
        SearchEngine: "Direct", RetrievedAt: DateTimeOffset.UtcNow);

    try
    {
        ResponseHtmlContent page = await fetcher.FetchContentAsync(urlInfo, ct);
        Console.WriteLine($"Fetched {page.Html.Length:N0} characters of HTML (HTTP {(int)page.StatusCode}, {page.ContentType}).");
        Console.WriteLine();

        ResponseExtractedContent content = await extractor.ExtractContentAsync(page, urlInfo, ct);
        PrintContent(content, index: null, excerptLength: 1000);
        return content.Error ? 1 : 0;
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
    PrintHeader($"pipeline: \"{query}\"",
        $"Client -> UrlRetriever (SearXNG at {searxngOptions.BaseUri}) -> ContentExtraction, up to {maxConcurrency} pages in parallel");

    var client = provider.GetRequiredService<WebSearchClient<SearchRequestOptions>>();
    var stopwatch = Stopwatch.StartNew();

    List<ResponseExtractedContent>? results =
        await client.SearchAndExtract(query, new SearchRequestOptions(Language: language), maxConcurrency, ct);

    if (results is null)
    {
        // WebSearchClient logs the underlying exception and returns null when the search step fails.
        PrintError($"The search step failed. Is SearXNG running at {searxngOptions.BaseUri}?");
        Console.WriteLine("  Start it from the repo root with:  docker compose up -d");
        Console.WriteLine("  Re-run with --verbose to see the underlying error.");
        return 1;
    }

    if (results.Count == 0)
    {
        PrintNoResultsHint();
        return 1;
    }

    for (int i = 0; i < results.Count; i++)
        PrintContent(results[i], index: i + 1, excerptLength: 300);

    int failed = results.Count(r => r.Error);
    Console.WriteLine($"{results.Count - failed} of {results.Count} pages extracted in {stopwatch.Elapsed.TotalSeconds:0.0}s ({failed} failed).");
    return 0;
}

// ===========================================================================
// Output helpers
// ===========================================================================
void PrintContent(ResponseExtractedContent c, int? index, int excerptLength)
{
    string prefix = index is null ? "" : $"[{index}] ";

    if (c.Error)
    {
        WriteColored($"{prefix}FAILED  {c.SourceUrlRetrival.Url}", ConsoleColor.Yellow);
        Console.WriteLine($"    {string.Join("; ", c.ErrorMessage ?? ["unknown error"])}");
        Console.WriteLine();
        return;
    }

    WriteColored($"{prefix}{c.Title}", ConsoleColor.Cyan);
    Console.WriteLine($"    URL:       {c.SourceUrlRetrival.Url}");
    if (c.SourceUrlRetrival.SearchEngine is not ("Direct" or null))
        Console.WriteLine($"    Engine:    {c.SourceUrlRetrival.SearchEngine} (score {c.SourceUrlRetrival.EngineRelevanceScore:0.00})");
    if (!string.IsNullOrWhiteSpace(c.Byline))
        Console.WriteLine($"    Byline:    {c.Byline}");
    if (!string.IsNullOrWhiteSpace(c.Language))
        Console.WriteLine($"    Language:  {c.Language}");
    var published = c.PublishedAt ?? c.SourceUrlRetrival.PublishedDate;
    if (published is not null)
        Console.WriteLine($"    Published: {published:yyyy-MM-dd}");
    Console.WriteLine($"    Text:      {c.MainText.Length:N0} characters");

    if (c.MainText.Length == 0)
        Console.WriteLine("    (No text extracted. The page probably renders with JavaScript; see PlaywrightWebPageFetcher.)");
    else
        Console.WriteLine($"    {Truncate(c.MainText, excerptLength)}");
    Console.WriteLine();
}

void PrintSearxngError(SearxngException ex)
{
    switch (ex)
    {
        case SearxngUnsupportedFormatException:
            PrintError("SearXNG refused the JSON request (HTTP 403): JSON output is disabled on this instance.");
            Console.WriteLine("  Add 'json' to search.formats in its settings.yml, or use this repo's: docker compose up -d");
            break;
        case SearxngUnavailableException:
            PrintError($"Could not reach SearXNG at {searxngOptions.BaseUri}: {ex.Message}");
            Console.WriteLine("  Start it from the repo root with:  docker compose up -d");
            break;
        default:
            PrintError($"Search failed: {ex.Message}");
            break;
    }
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
          search   <query>   Search only; list result URLs (UrlRetriever package).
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
