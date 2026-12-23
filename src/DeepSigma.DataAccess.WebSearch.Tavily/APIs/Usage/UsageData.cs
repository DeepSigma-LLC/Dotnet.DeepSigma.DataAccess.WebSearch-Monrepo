using DeepSigma.DataAccess.Web;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Tavily.Internal;

namespace DeepSigma.DataAccess.WebSearch.Tavily;

/// <summary>
/// The Tavily Usage API (<c>GET /usage</c>): credits used by this key and the account in the current billing cycle.
/// Free, but limited to 10 requests per 10 minutes.
/// </summary>
public sealed class UsageData : AbstractDataAPI
{
    /// <summary>The endpoint path.</summary>
    public const string Endpoint = "usage";

    internal UsageData(TavilyUtilities utilities) : base(utilities)
    {
    }

    /// <summary>Gets key and account usage, e.g. to check <see cref="TavilyAccountUsage.PlanCreditsLeft"/> before a batch.</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="WebSearchException">The request failed (e.g. <see cref="AuthenticationFailedException"/> for a bad key).</exception>
    public Task<TavilyUsageResponse?> GetUsage(CancellationToken cancellationToken = default) =>
        Utilities.GetAPIData(Endpoint, GetUsageFromJson, cancellationToken);

    /// <summary>Parses a Usage response. Throws on a Tavily error body.</summary>
    /// <param name="json">The raw JSON.</param>
    /// <exception cref="System.Text.Json.JsonException">The JSON is malformed or does not match the model.</exception>
    /// <exception cref="WebSearchException">The JSON is a Tavily error.</exception>
    public static TavilyUsageResponse? GetUsageFromJson(string json) =>
        Serializer.LoadFromJson<TavilyUsageResponse>(json, TavilyJsonContext.JsonOptions, TavilyResponseGuard.Guard);
}
