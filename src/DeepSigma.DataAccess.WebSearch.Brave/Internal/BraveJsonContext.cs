using System.Text.Json.Serialization;

namespace DeepSigma.DataAccess.WebSearch.Brave.Internal;

/// <summary>
/// Source-generated <see cref="JsonSerializerContext"/> for every Brave response model, so parsing is
/// trim-safe, AOT-compatible and needs no runtime reflection.
/// </summary>
[JsonSerializable(typeof(BraveWebSearchResponse))]
[JsonSerializable(typeof(BraveNewsSearchResponse))]
[JsonSerializable(typeof(BraveVideoSearchResponse))]
[JsonSerializable(typeof(BraveImageSearchResponse))]
[JsonSerializable(typeof(BraveSuggestResponse))]
[JsonSerializable(typeof(BraveSpellcheckResponse))]
[JsonSerializable(typeof(BraveErrorResponse))]
internal partial class BraveJsonContext : JsonSerializerContext;
