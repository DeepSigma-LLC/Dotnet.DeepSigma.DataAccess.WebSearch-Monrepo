using DeepSigma.DataAccess.Web;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Serper.Internal;

namespace DeepSigma.DataAccess.WebSearch.Serper;

/// <summary>Base class for the Serper API groups (<see cref="SearchData"/>, <see cref="NewsData"/>, ...).</summary>
public abstract class AbstractDataAPI
{
    private protected AbstractDataAPI(SerperUtilities utilities)
    {
        Utilities = utilities;
    }

    /// <summary>The client's settings.</summary>
    protected SerperOptions Options => Utilities.Options;

    internal SerperUtilities Utilities { get; }

    /// <summary>Validates <paramref name="query"/>, builds the request body and posts it to <paramref name="endpoint"/>.</summary>
    private protected Task<T?> Post<T>(string endpoint, string query, WebSearchOptions? options, Func<string, T?> parser,
        CancellationToken cancellationToken, bool paged = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);
        return Utilities.GetAPIData(endpoint, SerperRequest.From(query, options, paged), parser, cancellationToken);
    }

    /// <summary>The parser every group uses: Serper's options plus its error guard.</summary>
    private protected static T? Parse<T>(string json) =>
        Serializer.LoadFromJson<T>(json, SerperJsonContext.JsonOptions, SerperResponseGuard.Guard);
}
