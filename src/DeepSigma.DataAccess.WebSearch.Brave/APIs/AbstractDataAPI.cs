using DeepSigma.DataAccess.WebSearch.Brave.Internal;

namespace DeepSigma.DataAccess.WebSearch.Brave;

/// <summary>Base class for the Brave API groups (<see cref="WebData"/>, <see cref="NewsData"/>, ...).</summary>
public abstract class AbstractDataAPI
{
    private protected AbstractDataAPI(BraveApiUtilities utilities, BraveOptions options)
    {
        Utilities = utilities;
        Options = options;
    }

    /// <summary>The client settings.</summary>
    protected BraveOptions Options { get; }

    internal BraveApiUtilities Utilities { get; }

    /// <summary>Starts a URL for <paramref name="endpoint"/> (relative to <see cref="BraveOptions.BaseUri"/>) with the query.</summary>
    private protected static BraveUrlBuilder Url(string endpoint, string query) => new BraveUrlBuilder(endpoint).Add("q", query);

    /// <summary>Checks a query against Brave's documented limits.</summary>
    /// <exception cref="ArgumentException">The query is blank or longer than <paramref name="maxLength"/>.</exception>
    private protected static void RequireQuery(string query, int maxLength)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);
        if (query.Length > maxLength)
            throw new ArgumentException($"Brave accepts queries of at most {maxLength} characters.", nameof(query));
    }
}
