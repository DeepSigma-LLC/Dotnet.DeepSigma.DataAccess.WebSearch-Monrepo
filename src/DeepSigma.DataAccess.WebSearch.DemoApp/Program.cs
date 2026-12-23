// DeepSigma.DataAccess.WebSearch demo.
//
// Shows each package on its own and all of them together:
//   search   <query>  -> a search provider only   (IWebSearchProvider: SearXNG, Brave, SerpApi, Serper, Tavily)
//   extract  <url>    -> ContentExtraction only   (fetch + extract one page, no search provider needed)
//   pipeline <query>  -> Client                   (search -> fetch -> extract; the default)
//
// --provider picks the search provider: searxng (default), brave, serpapi, serper, tavily, fallback or merged.
//
// Run `dotnet run -- --help` for usage. See README.md in this folder for setup.

using System.Diagnostics;
using System.Text.RegularExpressions;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Brave;
using DeepSigma.DataAccess.WebSearch.Client;
using DeepSigma.DataAccess.WebSearch.ContentExtraction.Exceptions;
using DeepSigma.DataAccess.WebSearch.ContentExtraction.Extensions;
using DeepSigma.DataAccess.WebSearch.Searxng;
using DeepSigma.DataAccess.WebSearch.SerpApi;
using DeepSigma.DataAccess.WebSearch.Serper;
using DeepSigma.DataAccess.WebSearch.Tavily;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

// ---------------------------------------------------------------------------
// 1. Command line
// ---------------------------------------------------------------------------
var positional = new List<string>();
string? searxngOverride = null;
string? providerOverride = null;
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
        case "--provider" or "-p":
            if (i + 1 >= args.Length) { PrintError("--provider needs a name: searxng, brave, serpapi, serper, tavily, fallback or merged"); return 2; }
            providerOverride = args[++i].ToLowerInvariant();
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
//    (e.g. SearXNG__BaseUri=http://myhost:8080), then the command line.
//    API keys: BRAVE_API_KEY, SERPAPI_API_KEY, SERPER_API_KEY, TAVILY_API_KEY (or Brave__ApiKey, ...).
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

string? braveKey = config["Brave:ApiKey"] ?? config["BRAVE_API_KEY"];
string? serpApiKey = config["SerpApi:ApiKey"] ?? config["SERPAPI_API_KEY"];
string? serperKey = config["Serper:ApiKey"] ?? config["SERPER_API_KEY"];
string? tavilyKey = config["Tavily:ApiKey"] ?? config["TAVILY_API_KEY"];

// Providers that can run: SearXNG always; the API-based ones only with a key.
var available = new List<string> { SearxngClient.ProviderName };
if (!string.IsNullOrWhiteSpace(braveKey)) available.Add(BraveSearchAPI.ProviderName);
if (!string.IsNullOrWhiteSpace(serpApiKey)) available.Add(SerpApiAPI.ProviderName);
if (!string.IsNullOrWhiteSpace(serperKey)) available.Add(SerperAPI.ProviderName);
if (!string.IsNullOrWhiteSpace(tavilyKey)) available.Add(TavilyAPI.ProviderName);

string providerChoice = providerOverride ?? config["WebSearch:Provider"] ?? SearxngClient.ProviderName;
// The providers that "fallback" and "merged" combine, in order, limited to the available ones.
string[] combined = [.. (config.GetSection("WebSearch:Combine").Get<string[]>() ?? ["brave", "serper", "tavily", "serpapi", "searxng"])
    .Where(available.Contains)];

if (providerChoice is not ("fallback" or "merged") && !available.Contains(providerChoice))
{
    PrintError(providerChoice switch
    {
        "brave" => "The brave provider needs an API key: set BRAVE_API_KEY.",
        "serpapi" => "The serpapi provider needs an API key: set SERPAPI_API_KEY.",
        "serper" => "The serper provider needs an API key: set SERPER_API_KEY.",
        "tavily" => "The tavily provider needs an API key: set TAVILY_API_KEY.",
        _ => $"Unknown provider '{providerChoice}'. Use searxng, brave, serpapi, serper, tavily, fallback or merged.",
    });
    return 2;
}

// ---------------------------------------------------------------------------
// 3. Services: one registration call per package
// ---------------------------------------------------------------------------
var services = new ServiceCollection();
services.AddLogging(b => b
    .AddSimpleConsole(o => o.SingleLine = true)
    .SetMinimumLevel(verbose ? LogLevel.Information : LogLevel.None));

services.AddSearxng(searxngOptions);                                                 // Searxng: IWebSearchProvider "searxng"
if (available.Contains(BraveSearchAPI.ProviderName))
    services.AddBraveSearch(o => o.ApiKey = braveKey);                               // Brave: IWebSearchProvider "brave"
if (available.Contains(SerpApiAPI.ProviderName))
    services.AddSerpApi(o => o.ApiKey = serpApiKey);                                 // SerpApi: IWebSearchProvider "serpapi"
if (available.Contains(SerperAPI.ProviderName))
    services.AddSerper(o => o.ApiKey = serperKey);                                   // Serper: IWebSearchProvider "serper"
if (available.Contains(TavilyAPI.ProviderName))
    services.AddTavily(o => o.ApiKey = tavilyKey);                                   // Tavily: IWebSearchProvider "tavily"
services.AddWebPageDataExtraction(o => o.UserAgent = searxngOptions.UserAgent!);    // ContentExtraction: IPageFetcher + IContentExtractor
services.AddWebSearchClient();                                                      // Client: WebSearchClient

// Choose the default IWebSearchProvider (Client package helpers; providers are keyed by name).
switch (providerChoice)
{
    case "fallback": services.AddFallbackSearchProvider(combined); break;
    case "merged": services.AddMergedSearchProvider(combined); break;
    default: services.UseWebSearchProvider(providerChoice); break;
}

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
    PrintHeader($"search: \"{query}\"", $"IWebSearchProvider {DescribeProvider()}");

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
        Console.WriteLine($"    provider: {hit.Provider}{(hit.Engine is null ? "" : $"   engine: {hit.Engine}")}{(hit.Score is null ? "" : $"   score: {hit.Score:0.00}")}");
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
        $"Client -> {DescribeProvider()} -> ContentExtraction, up to {maxConcurrency} pages in parallel");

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
    if (hit is not null)
        Console.WriteLine($"    Provider:  {hit.Provider}{(hit.Engine is null ? "" : $" / {hit.Engine}")}{(hit.Score is null ? "" : $" (score {hit.Score:0.00})")}");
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
        ProviderUnavailableException when ex.Provider == SearxngClient.ProviderName =>
            $"Is SearXNG running at {searxngOptions.BaseUri}? Start it from the repo root with: docker compose up -d",
        ProviderUnavailableException => $"{ex.Provider} is unreachable; try again later or use --provider fallback.",
        ProviderConfigurationException => "Use this repo's SearXNG (docker compose up -d), or fix the instance's settings.yml.",
        RateLimitedException limited => $"Wait {(limited.RetryAfter is { } wait ? $"{wait.TotalSeconds:0}s" : "a little")} and try again, or use --provider fallback.",
        AuthenticationFailedException => ex.Provider switch
        {
            "brave" => "Check BRAVE_API_KEY.",
            "serpapi" => "Check SERPAPI_API_KEY.",
            "serper" => "Check SERPER_API_KEY.",
            "tavily" => "Check TAVILY_API_KEY.",
            _ => "Check the provider's credentials.",
        },
        QuotaExceededException => "The provider's quota is used up; wait for it to reset or use another provider.",
        InvalidSearchRequestException => "Check the query and options.",
        ProviderResponseException => "Re-run with --verbose to see the response details.",
    };
    Console.WriteLine($"  {hint}");
}

void PrintNoResultsHint()
{
    PrintError($"The search succeeded but returned no results ({providerChoice}).");
    if (providerChoice == SearxngClient.ProviderName)
    {
        Console.WriteLine("  SearXNG's upstream engines are probably blocking automated requests (CAPTCHAs / rate limits).");
        Console.WriteLine("  Wait a few minutes, or enable another engine in searxng/settings.yml. See Troubleshooting in the root README.");
    }
    if (available.Count > 1 && providerChoice is not "fallback")
        Console.WriteLine($"  Try --provider fallback to fall back across: {string.Join(", ", combined)}.");
}

string DescribeProvider() => providerChoice switch
{
    "searxng" => $"'searxng' (SearXNG at {searxngOptions.BaseUri})",
    "fallback" or "merged" => $"'{providerChoice}' over {string.Join(" -> ", combined)}",
    _ => $"'{providerChoice}'",
};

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
          search   <query>   Search only; list result URLs (a provider via IWebSearchProvider).
          extract  <url>     Fetch and extract a single page (ContentExtraction package).
                             Needs no search provider.

        Options:
          -p, --provider <name>
                             Search provider: searxng (default), brave, serpapi, serper, tavily,
                             fallback, merged. API providers need BRAVE_API_KEY, SERPAPI_API_KEY,
                             SERPER_API_KEY or TAVILY_API_KEY.
                             fallback/merged combine the available providers (WebSearch:Combine).
          --searxng <url>    SearXNG base URL (default: appsettings.json, then http://localhost:8080)
          -v, --verbose      Show library log output
          -h, --help         Show this help

        Examples:
          dotnet run -- "open source software"
          dotnet run -- search "dotnet 11 release"
          dotnet run -- --provider brave "open source software"
          dotnet run -- --provider fallback search "climate research"
          dotnet run -- extract https://en.wikipedia.org/wiki/Web_scraping

        If no query is given, you are prompted for one.
        """);
}
