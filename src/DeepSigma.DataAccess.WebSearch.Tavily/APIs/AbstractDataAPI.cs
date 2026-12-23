using DeepSigma.DataAccess.WebSearch.Tavily.Internal;

namespace DeepSigma.DataAccess.WebSearch.Tavily;

/// <summary>
/// Base class for the Tavily API groups (<see cref="SearchData"/>, <see cref="ExtractData"/>, <see cref="CrawlData"/>,
/// <see cref="MapData"/>, <see cref="UsageData"/>).
/// </summary>
public abstract class AbstractDataAPI
{
    private protected AbstractDataAPI(TavilyUtilities utilities)
    {
        Utilities = utilities;
    }

    /// <summary>The client's settings.</summary>
    protected TavilyOptions Options => Utilities.Options;

    internal TavilyUtilities Utilities { get; }
}
