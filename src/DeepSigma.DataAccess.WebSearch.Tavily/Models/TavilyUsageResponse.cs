using System.Text.Json;
using System.Text.Json.Serialization;

namespace DeepSigma.DataAccess.WebSearch.Tavily;

/// <summary>A Tavily Usage response (<c>GET /usage</c>): credits used by this key and by the account in the current billing cycle.</summary>
public sealed class TavilyUsageResponse
{
    /// <summary>Usage of the API key that made the request (<c>key</c>).</summary>
    [JsonPropertyName("key")]
    public TavilyKeyUsage? Key { get; set; }

    /// <summary>Usage of the whole account (<c>account</c>).</summary>
    [JsonPropertyName("account")]
    public TavilyAccountUsage? Account { get; set; }

    /// <summary>Fields this package does not model yet, keyed by their wire name.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalData { get; set; }
}

/// <summary>Credits used per endpoint. Shared by <see cref="TavilyKeyUsage"/> and <see cref="TavilyAccountUsage"/>.</summary>
public abstract class TavilyEndpointUsage
{
    /// <summary>Credits used by Search (<c>search_usage</c>).</summary>
    [JsonPropertyName("search_usage")]
    public decimal? SearchUsage { get; set; }

    /// <summary>Credits used by Extract (<c>extract_usage</c>).</summary>
    [JsonPropertyName("extract_usage")]
    public decimal? ExtractUsage { get; set; }

    /// <summary>Credits used by Crawl (<c>crawl_usage</c>).</summary>
    [JsonPropertyName("crawl_usage")]
    public decimal? CrawlUsage { get; set; }

    /// <summary>Credits used by Map (<c>map_usage</c>).</summary>
    [JsonPropertyName("map_usage")]
    public decimal? MapUsage { get; set; }

    /// <summary>Credits used by Research (<c>research_usage</c>).</summary>
    [JsonPropertyName("research_usage")]
    public decimal? ResearchUsage { get; set; }
}

/// <summary>Usage of one API key in the current billing cycle.</summary>
public sealed class TavilyKeyUsage : TavilyEndpointUsage
{
    /// <summary>Total credits this key used (<c>usage</c>).</summary>
    [JsonPropertyName("usage")]
    public decimal? Usage { get; set; }

    /// <summary>This key's credit limit (<c>limit</c>); <see langword="null"/> means unlimited.</summary>
    [JsonPropertyName("limit")]
    public decimal? Limit { get; set; }
}

/// <summary>Usage of the account in the current billing cycle.</summary>
public sealed class TavilyAccountUsage : TavilyEndpointUsage
{
    /// <summary>The plan name (<c>current_plan</c>), e.g. <c>Researcher</c> or <c>Bootstrap</c>.</summary>
    [JsonPropertyName("current_plan")]
    public string? CurrentPlan { get; set; }

    /// <summary>Plan credits used (<c>plan_usage</c>).</summary>
    [JsonPropertyName("plan_usage")]
    public decimal? PlanUsage { get; set; }

    /// <summary>Plan credits per month (<c>plan_limit</c>).</summary>
    [JsonPropertyName("plan_limit")]
    public decimal? PlanLimit { get; set; }

    /// <summary>Pay-as-you-go credits used (<c>paygo_usage</c>).</summary>
    [JsonPropertyName("paygo_usage")]
    public decimal? PaygoUsage { get; set; }

    /// <summary>Pay-as-you-go credit limit (<c>paygo_limit</c>).</summary>
    [JsonPropertyName("paygo_limit")]
    public decimal? PaygoLimit { get; set; }

    /// <summary>Plan credits left (<see cref="PlanLimit"/> − <see cref="PlanUsage"/>), or <see langword="null"/> when either is missing.</summary>
    [JsonIgnore]
    public decimal? PlanCreditsLeft => PlanLimit - PlanUsage;
}
