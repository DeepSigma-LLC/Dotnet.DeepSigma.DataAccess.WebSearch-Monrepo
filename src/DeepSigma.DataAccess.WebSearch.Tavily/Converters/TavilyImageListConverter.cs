using System.Text.Json;
using System.Text.Json.Serialization;

namespace DeepSigma.DataAccess.WebSearch.Tavily.Converters;

/// <summary>
/// Reads Tavily's <c>images</c> arrays, whose items are plain URL strings (descriptions off) or
/// <c>{"url": ..., "description": ...}</c> objects (descriptions on). <c>null</c> reads as an empty list and
/// <c>null</c> items are skipped.
/// </summary>
public sealed class TavilyImageListConverter : JsonConverter<List<TavilyImage>>
{
    /// <inheritdoc/>
    public override bool HandleNull => true;

    /// <inheritdoc/>
    public override List<TavilyImage> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return [];
        if (reader.TokenType != JsonTokenType.StartArray)
            throw new JsonException($"Expected an array of images but found {reader.TokenType}.");

        List<TavilyImage> images = [];
        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            switch (reader.TokenType)
            {
                case JsonTokenType.Null:
                    break;
                case JsonTokenType.String:
                    images.Add(new TavilyImage { Url = reader.GetString() });
                    break;
                case JsonTokenType.StartObject:
                    images.Add(ReadObject(ref reader));
                    break;
                default:
                    throw new JsonException($"Expected an image URL or object but found {reader.TokenType}.");
            }
        }
        return images;
    }

    private static TavilyImage ReadObject(ref Utf8JsonReader reader)
    {
        var image = new TavilyImage();
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            var name = reader.GetString();
            reader.Read();
            switch (name)
            {
                case "url" when reader.TokenType == JsonTokenType.String:
                    image.Url = reader.GetString();
                    break;
                case "description" when reader.TokenType == JsonTokenType.String:
                    image.Description = reader.GetString();
                    break;
                default:
                    reader.Skip();
                    break;
            }
        }
        return image;
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, List<TavilyImage> value, JsonSerializerOptions options)
    {
        writer.WriteStartArray();
        foreach (var image in value)
        {
            writer.WriteStartObject();
            writer.WriteString("url", image.Url);
            if (image.Description is not null)
                writer.WriteString("description", image.Description);
            writer.WriteEndObject();
        }
        writer.WriteEndArray();
    }
}
