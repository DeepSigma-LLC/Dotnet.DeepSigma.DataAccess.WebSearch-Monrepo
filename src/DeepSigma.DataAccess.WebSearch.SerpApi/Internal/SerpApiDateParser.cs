using System.Globalization;
using System.Text.RegularExpressions;

namespace DeepSigma.DataAccess.WebSearch.SerpApi.Internal;

/// <summary>
/// Best-effort parsing of the dates SerpApi copies from result pages: absolute (<c>Mar 3, 2024</c>,
/// <c>2024-03-03</c>) or relative (<c>3 days ago</c>, <c>1 hour ago</c>, <c>yesterday</c>).
/// </summary>
internal static partial class SerpApiDateParser
{
    /// <summary>Returns the parsed date (UTC), or <see langword="null"/> when <paramref name="text"/> is not a recognizable date.</summary>
    /// <param name="text">The displayed date.</param>
    /// <param name="now">The reference time for relative dates.</param>
    internal static DateTimeOffset? TryParse(string? text, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        var value = text.Trim();

        if (value.Equals("yesterday", StringComparison.OrdinalIgnoreCase))
            return now.AddDays(-1);

        if (RelativeDate().Match(value) is { Success: true } match)
        {
            var amount = int.Parse(match.Groups["n"].Value, CultureInfo.InvariantCulture);
            return match.Groups["unit"].Value.ToLowerInvariant() switch
            {
                "second" or "sec" => now.AddSeconds(-amount),
                "minute" or "min" => now.AddMinutes(-amount),
                "hour" or "hr" => now.AddHours(-amount),
                "day" => now.AddDays(-amount),
                "week" => now.AddDays(-7 * amount),
                "month" => now.AddMonths(-amount),
                "year" => now.AddYears(-amount),
                _ => null,
            };
        }

        return DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture,
            DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.AssumeUniversal, out var parsed)
            ? parsed
            : null;
    }

    [GeneratedRegex(@"^(?<n>\d{1,4})\s+(?<unit>second|sec|minute|min|hour|hr|day|week|month|year)s?\s+ago$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RelativeDate();
}
