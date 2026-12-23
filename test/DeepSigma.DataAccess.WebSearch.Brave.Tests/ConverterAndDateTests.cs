using System.Text.Json;
using DeepSigma.DataAccess.WebSearch.Brave.Internal;
using Xunit;

namespace DeepSigma.DataAccess.WebSearch.Brave.Tests;

public class ConverterAndDateTests
{
    [Theory]
    [InlineData("""{"views":1523000}""", 1523000L)]
    [InlineData("""{"views":"1523000"}""", 1523000L)]
    [InlineData("""{"views":"1,523,000"}""", 1523000L)]
    [InlineData("""{"views":12.0}""", 12L)]
    [InlineData("""{"views":"1.2M"}""", null)]
    [InlineData("""{"views":null}""", null)]
    [InlineData("""{"views":{"a":1}}""", null)]
    [InlineData("""{}""", null)]
    public void FlexibleInt64_ReadsNumbersAndNumericStrings(string json, long? expected)
    {
        var data = JsonSerializer.Deserialize(json, BraveJsonContext.Default.BraveVideoData);

        Assert.Equal(expected, data!.Views);
    }

    private static readonly DateTimeOffset Now = new(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("2024-01-14T10:00:00", null, "2024-01-14T10:00:00+00:00")]
    [InlineData("2024-01-14T10:00:00+02:00", null, "2024-01-14T08:00:00+00:00")]
    [InlineData(null, "January 14, 2024", "2024-01-14T00:00:00+00:00")]
    [InlineData(null, "Jan 14, 2024", "2024-01-14T00:00:00+00:00")]
    [InlineData(null, "3 hours ago", "2026-12-23T09:00:00+00:00")]
    [InlineData(null, "1 day ago", "2026-12-22T12:00:00+00:00")]
    [InlineData(null, "2 weeks ago", "2026-12-09T12:00:00+00:00")]
    [InlineData(null, "3 months ago", "2026-09-23T12:00:00+00:00")]
    [InlineData(null, "2 years ago", "2024-12-23T12:00:00+00:00")]
    [InlineData("not a date", "5 minutes ago", "2026-12-23T11:55:00+00:00")]
    public void Dates_ParseBestEffort(string? pageAge, string? age, string expected) =>
        Assert.Equal(DateTimeOffset.Parse(expected), BraveDateParser.Parse(pageAge, age, Now));

    [Theory]
    [InlineData(null, null)]
    [InlineData("", "")]
    [InlineData("yesterday-ish", "a while ago")]
    public void Dates_UnreadableValuesAreNull(string? pageAge, string? age) =>
        Assert.Null(BraveDateParser.Parse(pageAge, age, Now));
}
