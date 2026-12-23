using System.Globalization;
using DeepSigma.DataAccess.WebSearch.Abstraction;

namespace DeepSigma.DataAccess.WebSearch.Brave;

/// <summary>
/// A recency filter (Brave's <c>freshness</c>): one of the fixed periods, or a custom date range.
/// </summary>
/// <example>
/// <code>
/// var lastWeek = BraveFreshness.PastWeek;
/// var q1 = BraveFreshness.Between(new DateOnly(2024, 1, 1), new DateOnly(2024, 3, 31));
/// </code>
/// </example>
public readonly record struct BraveFreshness
{
    private BraveFreshness(string wireCode) => WireCode = wireCode;

    /// <summary>The value sent as <c>freshness</c>, e.g. <c>pw</c> or <c>2024-01-01to2024-03-31</c>.</summary>
    public string WireCode => field ?? throw new InvalidOperationException("Use one of the BraveFreshness factory members.");

    /// <summary>Discovered in the past 24 hours (<c>pd</c>).</summary>
    public static BraveFreshness PastDay { get; } = new("pd");

    /// <summary>Discovered in the past 7 days (<c>pw</c>).</summary>
    public static BraveFreshness PastWeek { get; } = new("pw");

    /// <summary>Discovered in the past 31 days (<c>pm</c>).</summary>
    public static BraveFreshness PastMonth { get; } = new("pm");

    /// <summary>Discovered in the past 365 days (<c>py</c>).</summary>
    public static BraveFreshness PastYear { get; } = new("py");

    /// <summary>Discovered between two dates, inclusive (<c>YYYY-MM-DDtoYYYY-MM-DD</c>).</summary>
    /// <param name="from">The first day of the range.</param>
    /// <param name="to">The last day of the range; cannot be before <paramref name="from"/>.</param>
    /// <exception cref="ArgumentException"><paramref name="to"/> is before <paramref name="from"/>.</exception>
    public static BraveFreshness Between(DateOnly from, DateOnly to) =>
        to >= from
            ? new($"{from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}to{to.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}")
            : throw new ArgumentException("The end of a freshness range cannot be before its start.", nameof(to));

    /// <summary>The fixed period matching a shared <see cref="TimeRange"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="range"/> is not a defined value.</exception>
    public static BraveFreshness From(TimeRange range) => range switch
    {
        TimeRange.Day => PastDay,
        TimeRange.Week => PastWeek,
        TimeRange.Month => PastMonth,
        TimeRange.Year => PastYear,
        _ => throw new ArgumentOutOfRangeException(nameof(range), range, null),
    };

    /// <inheritdoc/>
    public override string ToString() => WireCode;
}
