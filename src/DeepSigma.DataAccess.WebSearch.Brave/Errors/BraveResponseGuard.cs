using System.Text.Json;
using DeepSigma.DataAccess.Web;
using DeepSigma.DataAccess.WebSearch.Abstraction;
using DeepSigma.DataAccess.WebSearch.Brave.Internal;

namespace DeepSigma.DataAccess.WebSearch.Brave;

/// <summary>
/// Detects a Brave error body (<c>"type": "ErrorResponse"</c>) in a response that otherwise looks successful,
/// so it throws instead of parsing to an empty result.
/// </summary>
public static class BraveResponseGuard
{
    /// <summary>A <see cref="JsonResponseGuard"/> for <see cref="HttpApi"/> and <see cref="Serializer.LoadFromJson{T}(string, JsonSerializerOptions?, JsonResponseGuard?)"/>.</summary>
    /// <exception cref="WebSearchException">The JSON is a Brave error body.</exception>
    public static JsonResponseGuard Guard { get; } = Inspect;

    /// <summary>Throws when <paramref name="json"/> is a Brave error body; does nothing for other JSON (or non-JSON).</summary>
    /// <param name="json">A raw response body.</param>
    /// <exception cref="WebSearchException">The JSON is a Brave error body.</exception>
    public static void Check(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return;

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException)
        {
            return; // Not JSON: the parser reports it.
        }

        using (document)
            Inspect(document.RootElement);
    }

    private static void Inspect(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("type", out var type)
            || type.ValueKind != JsonValueKind.String
            || type.GetString() != "ErrorResponse")
            return;

        BraveError? error;
        try
        {
            error = root.Deserialize(BraveJsonContext.Default.BraveErrorResponse)?.Error;
        }
        catch (JsonException)
        {
            error = null;
        }

        throw BraveErrorMapper.Map(error, error?.Status ?? 0, retryAfter: null, rawBody: root.GetRawText());
    }
}
