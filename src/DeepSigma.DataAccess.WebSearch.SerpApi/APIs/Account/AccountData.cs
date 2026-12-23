using DeepSigma.DataAccess.Web;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.SerpApi.Internal;

namespace DeepSigma.DataAccess.WebSearch.SerpApi;

/// <summary>The SerpApi Account API (<c>/account.json</c>): plan and usage. Free: it does not count toward your searches.</summary>
public sealed class AccountData : AbstractDataAPI
{
    /// <summary>The endpoint path.</summary>
    public const string Endpoint = "account.json";

    internal AccountData(SerpApiUtilities utilities) : base(utilities)
    {
    }

    /// <summary>Gets your account, plan and usage, e.g. to check <see cref="SerpApiAccount.TotalSearchesLeft"/> before a batch.</summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="WebSearchException">The request failed (e.g. <see cref="AuthenticationFailedException"/> for a bad key).</exception>
    public Task<SerpApiAccount?> GetAccount(CancellationToken cancellationToken = default) =>
        Utilities.GetAPIData(Url(Endpoint).Build(), Endpoint, GetAccountFromJson, cancellationToken);

    /// <summary>Parses an Account API response. Throws on a SerpApi error body.</summary>
    /// <param name="json">The raw JSON.</param>
    /// <exception cref="System.Text.Json.JsonException">The JSON is malformed or does not match the model.</exception>
    /// <exception cref="WebSearchException">The JSON is a SerpApi error.</exception>
    public static SerpApiAccount? GetAccountFromJson(string json) =>
        Serializer.LoadFromJson<SerpApiAccount>(json, SerpApiJsonContext.JsonOptions, SerpApiResponseGuard.Guard);
}
