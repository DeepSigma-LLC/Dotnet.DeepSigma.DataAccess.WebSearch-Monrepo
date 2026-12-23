using System.Globalization;
using System.Text.RegularExpressions;

namespace DeepSigma.DataAccess.WebSearch.Brave.Internal;

/// <summary>
/// Best-effort parsing of Brave's date fields: <c>page_age</c> (usually ISO 8601, e.g. <c>2024-01-14T10:00:00</c>)
/// and <c>age</c> (free text such as <c>3 hours ago</c> or <c>January 14, 2024</c>).
/// </summary>
internal static partial class BraveDateParser
{
    private static readonly string[] AbsoluteFormats =
    [
        "MMMM d, yyyy", "MMM d, yyyy", "d MMMM yyyy", "d MMM yyyy", "yyyy-MM-dd",
    ];

    /// <summary>
    /// Returns the publication time from <paramref name="pageAge"/>, falling back to <paramref name="age"/>.
    /// Timestamps without an offset are taken as UTC. <see langword="null"/> when neither can be read.
    /// </summary>
    internal static DateTimeOffset? Parse(string? pageAge, string? age, DateTimeOffset now) =>
        ParseAbsolute(pageAge) ?? ParseAbsolute(age) ?? ParseRelative(age, now);

    private static DateTimeOffset? ParseAbsolute(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        const DateTimeStyles styles = DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal | DateTimeStyles.AllowWhiteSpaces;
        var text = value.Trim();

        if (DateTimeOffset.TryParseExact(text, AbsoluteFormats, CultureInfo.InvariantCulture, styles, out var exact))
            return exact;

        // ISO 8601 and similar machine formats; must contain a digit run that looks like a year.
        return YearPattern().IsMatch(text) && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, styles, out var parsed)
            ? parsed
            : null;
    }

    private static DateTimeOffset? ParseRelative(string? value, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var match = RelativePattern().Match(value);
        if (!match.Success || !int.TryParse(match.Groups["n"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n))
            return null;

        return match.Groups["unit"].Value.ToLowerInvariant() switch
        {
            "second" => now.AddSeconds(-n),
            "minute" => now.AddMinutes(-n),
            "hour" => now.AddHours(-n),
            "day" => now.AddDays(-n),
            "week" => now.AddDays(-7 * n),
            "month" => now.AddMonths(-n),
            "year" => now.AddYears(-n),
            _ => null,
        };
    }

    [GeneratedRegex(@"^\s*(?<n>\d+)\s+(?<unit>second|minute|hour|day|week|month|year)s?\s+ago\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RelativePattern();

    [GeneratedRegex(@"\b\d{4}\b")]
    private static partial Regex YearPattern();
}
