using System.Text.Json.Serialization;

namespace DeepSigma.DataAccess.WebSearch.SerpApi;

/// <summary>Your SerpApi account, plan and usage (Account API, <c>account.json</c>). Fetching it costs no searches.</summary>
public sealed class SerpApiAccount
{
    /// <summary>The account id.</summary>
    [JsonPropertyName("account_id")]
    public string? AccountId { get; set; }

    /// <summary>The account's API key, as SerpApi echoes it. Treat it as a secret.</summary>
    [JsonPropertyName("api_key")]
    public string? ApiKey { get; set; }

    /// <summary>The account e-mail address.</summary>
    [JsonPropertyName("account_email")]
    public string? AccountEmail { get; set; }

    /// <summary>The account status, e.g. <c>Active</c>.</summary>
    [JsonPropertyName("account_status")]
    public string? AccountStatus { get; set; }

    /// <summary>The plan id, e.g. <c>free</c> or <c>bigdata</c>.</summary>
    [JsonPropertyName("plan_id")]
    public string? PlanId { get; set; }

    /// <summary>The plan name, e.g. <c>Free Plan</c>.</summary>
    [JsonPropertyName("plan_name")]
    public string? PlanName { get; set; }

    /// <summary>The plan's monthly price in USD.</summary>
    [JsonPropertyName("plan_monthly_price")]
    public decimal? PlanMonthlyPrice { get; set; }

    /// <summary>When the plan renews (e.g. <c>2027-01-23</c>); <see langword="null"/> without an active plan.</summary>
    [JsonPropertyName("plan_renewal_date")]
    public string? PlanRenewalDate { get; set; }

    /// <summary>Searches included per month.</summary>
    [JsonPropertyName("searches_per_month")]
    public int? SearchesPerMonth { get; set; }

    /// <summary>Plan searches left this month.</summary>
    [JsonPropertyName("plan_searches_left")]
    public int? PlanSearchesLeft { get; set; }

    /// <summary>Extra purchased credits.</summary>
    [JsonPropertyName("extra_credits")]
    public int? ExtraCredits { get; set; }

    /// <summary>All searches left (plan + extra credits).</summary>
    [JsonPropertyName("total_searches_left")]
    public int? TotalSearchesLeft { get; set; }

    /// <summary>Searches used this month.</summary>
    [JsonPropertyName("this_month_usage")]
    public int? ThisMonthUsage { get; set; }

    /// <summary>Searches made in the current hour.</summary>
    [JsonPropertyName("this_hour_searches")]
    public int? ThisHourSearches { get; set; }

    /// <summary>Searches made in the last hour.</summary>
    [JsonPropertyName("last_hour_searches")]
    public int? LastHourSearches { get; set; }

    /// <summary>The account's hourly throughput limit.</summary>
    [JsonPropertyName("account_rate_limit_per_hour")]
    public int? AccountRateLimitPerHour { get; set; }
}

/// <summary>A location usable as the <c>location</c> search parameter (Locations API, <c>locations.json</c>).</summary>
public sealed class SerpApiLocation
{
    /// <summary>SerpApi's id for the location.</summary>
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    /// <summary>Google's id for the location.</summary>
    [JsonPropertyName("google_id")]
    public long? GoogleId { get; set; }

    /// <summary>Google's id for the parent location.</summary>
    [JsonPropertyName("google_parent_id")]
    public long? GoogleParentId { get; set; }

    /// <summary>The short name, e.g. <c>Austin, TX</c>.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>The full name to pass as <see cref="SerpApiSearchOptions.Location"/>, e.g. <c>Austin, TX,Texas,United States</c>.</summary>
    [JsonPropertyName("canonical_name")]
    public string? CanonicalName { get; set; }

    /// <summary>The ISO 3166-1 alpha-2 country code, e.g. <c>US</c>.</summary>
    [JsonPropertyName("country_code")]
    public string? CountryCode { get; set; }

    /// <summary>The location type, e.g. <c>City</c> or <c>DMA Region</c>.</summary>
    [JsonPropertyName("target_type")]
    public string? TargetType { get; set; }

    /// <summary>Google's estimated reach (people) for the location.</summary>
    [JsonPropertyName("reach")]
    public long? Reach { get; set; }

    /// <summary>The coordinates as <c>[longitude, latitude]</c>, when known.</summary>
    [JsonPropertyName("gps")]
    public List<double>? Gps { get; set; }
}
