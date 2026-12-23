namespace DeepSigma.DataAccess.WebSearch.Serper.Internal;

/// <summary>
/// Turns a shared (page, page size) pair into a Serper (<c>page</c>, <c>num</c>) request plus the slice of the
/// returned results to keep, since Serper only accepts the page sizes in <see cref="SerperSearchOptions.AllowedPageSizes"/>.
/// </summary>
/// <param name="Page">The Serper <c>page</c> to request.</param>
/// <param name="Num">The Serper <c>num</c> to request, or <see langword="null"/> for Serper's default (10).</param>
/// <param name="Skip">How many returned results to skip.</param>
/// <param name="Take">How many results to keep, or <see langword="null"/> for all.</param>
internal readonly record struct SerperPaging(int Page, int? Num, int Skip, int? Take)
{
    /// <summary>
    /// Picks the smallest allowed page size whose page holds the whole wanted window
    /// [(page − 1) × size, page × size). When none does (only possible near multiples of 100), it uses 100 and the
    /// window may come back short.
    /// </summary>
    internal static SerperPaging Plan(int page, int? size)
    {
        if (size is not { } wanted)
            return new(page, null, 0, null);

        var start = (page - 1) * wanted;
        foreach (var n in SerperSearchOptions.AllowedPageSizes)
        {
            if (n >= wanted && start % n + wanted <= n)
                return new(start / n + 1, n, start % n, wanted);
        }

        var max = SerperSearchOptions.AllowedPageSizes[^1];
        return new(start / max + 1, max, start % max, wanted);
    }
}
