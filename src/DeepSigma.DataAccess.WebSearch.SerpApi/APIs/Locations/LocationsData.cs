using DeepSigma.DataAccess.Web;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.SerpApi.Internal;

namespace DeepSigma.DataAccess.WebSearch.SerpApi;

/// <summary>
/// The SerpApi Locations API (<c>/locations.json</c>): finds values for <see cref="SerpApiSearchOptions.Location"/>.
/// Free, and needs no API key (none is sent).
/// </summary>
public sealed class LocationsData : AbstractDataAPI
{
    /// <summary>The endpoint path.</summary>
    public const string Endpoint = "locations.json";

    internal LocationsData(SerpApiUtilities utilities) : base(utilities)
    {
    }

    /// <summary>Finds locations whose name contains <paramref name="query"/>, ordered by reach.</summary>
    /// <param name="query">Part of a location name (<c>q</c>), e.g. <c>Austin</c>. <see langword="null"/> lists the top locations.</param>
    /// <param name="limit">The most locations to return (<c>limit</c>), 1 or greater. <see langword="null"/> uses SerpApi's default.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="limit"/> is less than 1.</exception>
    /// <exception cref="WebSearchException">The request failed.</exception>
    public Task<List<SerpApiLocation>?> GetLocations(string? query = null, int? limit = null, CancellationToken cancellationToken = default)
    {
        if (limit is < 1)
            throw new ArgumentOutOfRangeException(nameof(limit), limit, "limit must be 1 or greater.");

        var url = Url(Endpoint, includeKey: false).Add("q", query?.Trim()).Add("limit", limit).Build();
        return Utilities.GetAPIData(url, Endpoint, GetLocationsFromJson, cancellationToken);
    }

    /// <summary>Parses a Locations API response (a JSON array). Throws on a SerpApi error body.</summary>
    /// <param name="json">The raw JSON.</param>
    /// <exception cref="System.Text.Json.JsonException">The JSON is malformed or does not match the model.</exception>
    /// <exception cref="WebSearchException">The JSON is a SerpApi error.</exception>
    public static List<SerpApiLocation>? GetLocationsFromJson(string json) =>
        Serializer.LoadFromJson<List<SerpApiLocation>>(json, SerpApiJsonContext.JsonOptions, SerpApiResponseGuard.Guard);
}
