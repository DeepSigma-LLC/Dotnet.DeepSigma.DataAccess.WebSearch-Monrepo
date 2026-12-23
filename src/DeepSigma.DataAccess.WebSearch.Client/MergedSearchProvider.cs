using System.Runtime.ExceptionServices;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace DeepSigma.DataAccess.WebSearch.Client;

/// <summary>
/// An <see cref="IWebSearchProvider"/> that searches several providers at the same time and merges their hits:
/// interleaved by rank (each provider's #1, then each provider's #2, ...), with duplicate URLs removed.
/// </summary>
/// <remarks>
/// <para>
/// A provider that fails is skipped as long as at least one succeeds; if all fail, the first provider's exception
/// is rethrown. Merged hits keep the name of the provider that produced them and get a new
/// <see cref="SearchHit.Rank"/> for their position in the merged list.
/// </para>
/// <para>
/// URLs are treated as duplicates when they differ only by scheme, a leading <c>www.</c>, a trailing slash,
/// a fragment, or letter case.
/// </para>
/// </remarks>
public sealed class MergedSearchProvider : IWebSearchProvider
{
    /// <summary>The name this provider reports and its DI service key: <c>merged</c>.</summary>
    public const string ProviderName = "merged";

    private readonly IReadOnlyList<IWebSearchProvider> _providers;
    private readonly ILogger _logger;

    /// <summary>Creates a merged provider.</summary>
    /// <param name="providers">The providers to search. At least one is required; order breaks ties between equal ranks.</param>
    /// <param name="logger">Optional logger; each skipped provider is logged as a warning.</param>
    /// <exception cref="ArgumentException"><paramref name="providers"/> is empty.</exception>
    public MergedSearchProvider(IEnumerable<IWebSearchProvider> providers, ILogger<MergedSearchProvider>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(providers);
        _providers = [.. providers];
        if (_providers.Count == 0)
            throw new ArgumentException("A merged provider needs at least one provider.", nameof(providers));
        _logger = logger ?? NullLogger<MergedSearchProvider>.Instance;
    }

    /// <summary>The providers that are searched.</summary>
    public IReadOnlyList<IWebSearchProvider> Providers => _providers;

    /// <inheritdoc/>
    public string Name => ProviderName;

    /// <inheritdoc/>
    public async Task<IReadOnlyList<SearchHit>> SearchAsync(string query, WebSearchOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);

        var answers = await Task.WhenAll(_providers.Select(p => SearchOneAsync(p, query, options, cancellationToken)))
            .ConfigureAwait(false);

        if (answers.All(a => a.Error is not null))
            ExceptionDispatchInfo.Throw(answers[0].Error!);

        return Merge(answers.Select(a => a.Hits).ToList());
    }

    /// <summary>Interleaves hit lists by rank and removes duplicate URLs.</summary>
    internal static IReadOnlyList<SearchHit> Merge(IReadOnlyList<IReadOnlyList<SearchHit>> lists)
    {
        HashSet<string> seen = [with(StringComparer.OrdinalIgnoreCase)];
        List<SearchHit> merged = [with(capacity: lists.Sum(l => l.Count))];

        for (int position = 0; ; position++)
        {
            bool anyLeft = false;
            foreach (var list in lists)
            {
                if (position >= list.Count)
                    continue;

                anyLeft = true;
                var hit = list[position];
                if (seen.Add(DedupKey(hit.Url)))
                    merged.Add(hit with { Rank = merged.Count + 1 });
            }

            if (!anyLeft)
                return merged;
        }
    }

    /// <summary>A key that is equal for URLs differing only by scheme, <c>www.</c>, trailing slash or fragment.</summary>
    internal static string DedupKey(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return url.Trim();

        var host = uri.Host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? uri.Host[4..] : uri.Host;
        var path = uri.AbsolutePath.TrimEnd('/');
        return $"{host}{path}{uri.Query}";
    }

    private async Task<(IReadOnlyList<SearchHit> Hits, WebSearchException? Error)> SearchOneAsync(
        IWebSearchProvider provider, string query, WebSearchOptions? options, CancellationToken cancellationToken)
    {
        try
        {
            return (await provider.SearchAsync(query, options, cancellationToken).ConfigureAwait(false), null);
        }
        catch (WebSearchException ex)
        {
            _logger.LogWarning(ex, "{Provider} failed ({Kind}); merging the other providers' results", provider.Name, ex.GetType().Name);
            return ([], ex);
        }
    }
}
