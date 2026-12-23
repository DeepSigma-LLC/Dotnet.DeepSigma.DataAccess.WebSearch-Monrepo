using DeepSigma.DataAccess.WebSearch.SerpApi.Internal;

namespace DeepSigma.DataAccess.WebSearch.SerpApi;

/// <summary>Base class for the SerpApi API groups (<see cref="SearchData"/>, <see cref="AccountData"/>, <see cref="LocationsData"/>).</summary>
public abstract class AbstractDataAPI
{
    private protected AbstractDataAPI(SerpApiUtilities utilities)
    {
        Utilities = utilities;
    }

    /// <summary>The client's settings.</summary>
    protected SerpApiOptions Options => Utilities.Options;

    internal SerpApiUtilities Utilities { get; }

    /// <summary>Starts a URL for <paramref name="endpoint"/>, with the API key applied when <paramref name="includeKey"/> is set.</summary>
    private protected SerpApiUrlBuilder Url(string endpoint, bool includeKey = true) =>
        new(Options.BaseUri, endpoint, includeKey ? Options.ApiKey : null);
}
