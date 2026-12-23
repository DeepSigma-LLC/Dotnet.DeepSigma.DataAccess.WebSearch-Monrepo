using System.Text.Json;
using DeepSigma.DataAccess.WebSearch.Serper.Converters;
using Xunit;

namespace DeepSigma.DataAccess.WebSearch.Serper.Tests;

public class ConverterTests
{
    private sealed class Holder
    {
        [System.Text.Json.Serialization.JsonConverter(typeof(FlexibleStringConverter))]
        public string? Value { get; set; }
    }

    [Theory]
    [InlineData("""{"Value":"50+"}""", "50+")]
    [InlineData("""{"Value":12}""", "12")]
    [InlineData("""{"Value":9876543210987654321}""", "9876543210987654321")]
    [InlineData("""{"Value":1.5}""", "1.5")]
    [InlineData("""{"Value":true}""", "true")]
    [InlineData("""{"Value":null}""", null)]
    [InlineData("""{"Value":{"a":1}}""", null)]
    [InlineData("""{"Value":[1,2]}""", null)]
    public void FlexibleString_ReadsScalarsAsText(string json, string? expected)
    {
#pragma warning disable IL2026, IL3050 // Test-only reflection serialization.
        var holder = JsonSerializer.Deserialize<Holder>(json);
#pragma warning restore IL2026, IL3050
        Assert.Equal(expected, holder!.Value);
    }
}
