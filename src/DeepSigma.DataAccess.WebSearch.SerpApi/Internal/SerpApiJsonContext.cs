using System.Text.Json;
using System.Text.Json.Serialization;
using DeepSigma.DataAccess.Web;

namespace DeepSigma.DataAccess.WebSearch.SerpApi.Internal;

/// <summary>
/// Source-generated <see cref="JsonSerializerContext"/> for the SerpApi models, so deserialization is trim-safe,
/// AOT-compatible and reflection-free.
/// </summary>
[JsonSerializable(typeof(GoogleSearchResponse))]
[JsonSerializable(typeof(SerpApiSearchResponse))]
[JsonSerializable(typeof(SerpApiAccount))]
[JsonSerializable(typeof(List<SerpApiLocation>))]
internal partial class SerpApiJsonContext : JsonSerializerContext
{
    /// <summary>
    /// The options every SerpApi parse uses: the DeepSigma defaults, this context, and numbers accepted as strings
    /// (SerpApi sometimes quotes numeric values).
    /// </summary>
    internal static readonly JsonSerializerOptions JsonOptions = new(Serializer.DefaultJsonOptions)
    {
        TypeInfoResolver = Default,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };
}
