using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DeepSigma.DataAccess.WebSearch.Brave.Converters;

/// <summary>
/// Reads a count that Brave sends sometimes as a JSON number and sometimes as a string (e.g. video <c>views</c>:
/// <c>1234</c>, <c>"1234"</c> or <c>"1,234"</c>). Anything that is not a whole number reads as <see langword="null"/>.
/// </summary>
public sealed class FlexibleInt64Converter : JsonConverter<long?>
{
    /// <inheritdoc/>
    public override bool HandleNull => true;

    /// <inheritdoc/>
    public override long? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.Number:
                return reader.TryGetInt64(out var number) ? number
                    : reader.TryGetDouble(out var real) && real is >= long.MinValue and <= long.MaxValue ? (long)real
                    : null;
            case JsonTokenType.String:
                var text = reader.GetString();
                return long.TryParse(text, NumberStyles.AllowThousands | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite,
                    CultureInfo.InvariantCulture, out var parsed) ? parsed : null;
            case JsonTokenType.Null:
                return null;
            default:
                reader.Skip();
                return null;
        }
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, long? value, JsonSerializerOptions options)
    {
        if (value is { } v)
            writer.WriteNumberValue(v);
        else
            writer.WriteNullValue();
    }
}
