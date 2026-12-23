using System.Text.Json;
using System.Text.Json.Serialization;
using DeepSigma.DataAccess.Web;

namespace DeepSigma.DataAccess.WebSearch.Serper.Internal;

/// <summary>
/// Source-generated <see cref="JsonSerializerContext"/> for the Serper models and request body, so serialization is
/// trim-safe, AOT-compatible and reflection-free.
/// </summary>
[JsonSerializable(typeof(SerperRequest))]
[JsonSerializable(typeof(SerperSearchResponse))]
[JsonSerializable(typeof(SerperNewsResponse))]
[JsonSerializable(typeof(SerperImagesResponse))]
[JsonSerializable(typeof(SerperVideosResponse))]
[JsonSerializable(typeof(SerperPlacesResponse))]
[JsonSerializable(typeof(SerperShoppingResponse))]
[JsonSerializable(typeof(SerperScholarResponse))]
[JsonSerializable(typeof(SerperAutocompleteResponse))]
internal partial class SerperJsonContext : JsonSerializerContext
{
    /// <summary>
    /// The options every Serper parse uses: the DeepSigma defaults, this context, and numbers accepted as strings.
    /// </summary>
    internal static readonly JsonSerializerOptions JsonOptions = new(Serializer.DefaultJsonOptions)
    {
        TypeInfoResolver = Default,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };
}
