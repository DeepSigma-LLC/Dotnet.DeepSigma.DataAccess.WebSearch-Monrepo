using System.Text.Json;
using System.Text.Json.Serialization;

namespace DeepSigma.DataAccess.WebSearch.SerpApi;

/// <summary>
/// A SerpApi Search API response in the shape shared by most engines: metadata, the parameters used, organic
/// results and pagination. Engine-specific blocks that have no typed property are kept in <see cref="AdditionalData"/>.
/// </summary>
/// <remarks>
/// Use <see cref="GoogleSearchResponse"/> for the Google engine, which adds the answer box, knowledge graph and
/// related questions.
/// </remarks>
public class SerpApiSearchResponse
{
    /// <summary>The search's id, status, timings and links (<c>search_metadata</c>).</summary>
    [JsonPropertyName("search_metadata")]
    public SearchMetadata? SearchMetadata { get; set; }

    /// <summary>The parameters SerpApi ran the search with (<c>search_parameters</c>). Values are usually strings.</summary>
    [JsonPropertyName("search_parameters")]
    public Dictionary<string, JsonElement>? SearchParameters { get; set; }

    /// <summary>Totals and the state of the organic results (<c>search_information</c>).</summary>
    [JsonPropertyName("search_information")]
    public SearchInformation? SearchInformation { get; set; }

    /// <summary>The organic (non-ad) results (<c>organic_results</c>). Empty when the engine found nothing.</summary>
    [JsonPropertyName("organic_results")]
    public List<OrganicResult> OrganicResults { get; set; } = [];

    /// <summary>Links to the engine's own result pages (<c>pagination</c>).</summary>
    [JsonPropertyName("pagination")]
    public Pagination? Pagination { get; set; }

    /// <summary>SerpApi links to the next and other result pages (<c>serpapi_pagination</c>).</summary>
    [JsonPropertyName("serpapi_pagination")]
    public SerpApiPagination? SerpApiPagination { get; set; }

    /// <summary>
    /// SerpApi's message when the search found nothing (<c>error</c>), e.g. "Google hasn't returned any results for
    /// this query." Real errors are thrown as exceptions, so this is only set for empty searches.
    /// </summary>
    [JsonPropertyName("error")]
    public string? Error { get; set; }

    /// <summary>Every other top-level block (ads, local results, top stories, ...) as raw JSON.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; set; }
}

/// <summary>The Google engine's response (<c>engine=google</c>).</summary>
public sealed class GoogleSearchResponse : SerpApiSearchResponse
{
    /// <summary>Google's direct answer or featured snippet (<c>answer_box</c>), when shown.</summary>
    [JsonPropertyName("answer_box")]
    public AnswerBox? AnswerBox { get; set; }

    /// <summary>The knowledge panel (<c>knowledge_graph</c>), when shown.</summary>
    [JsonPropertyName("knowledge_graph")]
    public KnowledgeGraph? KnowledgeGraph { get; set; }

    /// <summary>"People also ask" questions (<c>related_questions</c>).</summary>
    [JsonPropertyName("related_questions")]
    public List<RelatedQuestion> RelatedQuestions { get; set; } = [];
}

/// <summary>A search's id, status, timings and links (<c>search_metadata</c>).</summary>
public sealed class SearchMetadata
{
    /// <summary>The search's id, usable with the Search Archive API.</summary>
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    /// <summary><c>Processing</c>, <c>Queued</c>, <c>Success</c> or <c>Error</c>.</summary>
    [JsonPropertyName("status")]
    public string? Status { get; set; }

    /// <summary>The archived JSON result.</summary>
    [JsonPropertyName("json_endpoint")]
    public string? JsonEndpoint { get; set; }

    /// <summary>When the search was created, as SerpApi formats it (e.g. <c>2024-03-14 14:21:33 UTC</c>).</summary>
    [JsonPropertyName("created_at")]
    public string? CreatedAt { get; set; }

    /// <summary>When the search was processed, as SerpApi formats it.</summary>
    [JsonPropertyName("processed_at")]
    public string? ProcessedAt { get; set; }

    /// <summary>The Google URL SerpApi scraped (Google engines).</summary>
    [JsonPropertyName("google_url")]
    public string? GoogleUrl { get; set; }

    /// <summary>The archived raw HTML of the results page.</summary>
    [JsonPropertyName("raw_html_file")]
    public string? RawHtmlFile { get; set; }

    /// <summary>Total time the search took, in seconds.</summary>
    [JsonPropertyName("total_time_taken")]
    public double? TotalTimeTaken { get; set; }
}

/// <summary>Totals and the state of the organic results (<c>search_information</c>).</summary>
public sealed class SearchInformation
{
    /// <summary>
    /// The state of the organic results, e.g. <c>Results for exact spelling</c>, or <c>Fully empty</c> when there are none.
    /// </summary>
    [JsonPropertyName("organic_results_state")]
    public string? OrganicResultsState { get; set; }

    /// <summary>The query as the engine displayed it.</summary>
    [JsonPropertyName("query_displayed")]
    public string? QueryDisplayed { get; set; }

    /// <summary>The engine's estimated total number of results.</summary>
    [JsonPropertyName("total_results")]
    public long? TotalResults { get; set; }

    /// <summary>The time the engine displayed for the search, in seconds.</summary>
    [JsonPropertyName("time_taken_displayed")]
    public double? TimeTakenDisplayed { get; set; }

    /// <summary>The corrected query the results are for, when the engine auto-corrected it.</summary>
    [JsonPropertyName("results_for")]
    public string? ResultsFor { get; set; }

    /// <summary>The spelling the engine suggested ("Did you mean"), when shown.</summary>
    [JsonPropertyName("spelling_fix")]
    public string? SpellingFix { get; set; }
}

/// <summary>Links to the engine's own result pages (<c>pagination</c>).</summary>
public sealed class Pagination
{
    /// <summary>The current page number.</summary>
    [JsonPropertyName("current")]
    public int? Current { get; set; }

    /// <summary>The engine's URL for the next page.</summary>
    [JsonPropertyName("next")]
    public string? Next { get; set; }

    /// <summary>The engine's URLs for other pages, keyed by page number.</summary>
    [JsonPropertyName("other_pages")]
    public Dictionary<string, string>? OtherPages { get; set; }
}

/// <summary>SerpApi links to the next and other result pages (<c>serpapi_pagination</c>). These links do not contain your key.</summary>
public sealed class SerpApiPagination
{
    /// <summary>The current page number.</summary>
    [JsonPropertyName("current")]
    public int? Current { get; set; }

    /// <summary>The SerpApi URL for the next page.</summary>
    [JsonPropertyName("next_link")]
    public string? NextLink { get; set; }

    /// <summary>The SerpApi URL for the next page (same as <see cref="NextLink"/>).</summary>
    [JsonPropertyName("next")]
    public string? Next { get; set; }

    /// <summary>The SerpApi URLs for other pages, keyed by page number.</summary>
    [JsonPropertyName("other_pages")]
    public Dictionary<string, string>? OtherPages { get; set; }
}
