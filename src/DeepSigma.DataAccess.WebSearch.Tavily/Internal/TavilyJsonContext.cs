using System.Text.Json;
using System.Text.Json.Serialization;
using DeepSigma.DataAccess.Web;

namespace DeepSigma.DataAccess.WebSearch.Tavily.Internal;

/// <summary>
/// Source-generated <see cref="JsonSerializerContext"/> for the Tavily request bodies and response models, so
/// (de)serialization is trim-safe, AOT-compatible and reflection-free. Request bodies omit null members.
/// </summary>
[JsonSourceGenerationOptions(DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(SearchBody))]
[JsonSerializable(typeof(ExtractBody))]
[JsonSerializable(typeof(SiteBody))]
[JsonSerializable(typeof(TavilySearchResponse))]
[JsonSerializable(typeof(TavilyExtractResponse))]
[JsonSerializable(typeof(TavilyCrawlResponse))]
[JsonSerializable(typeof(TavilyMapResponse))]
[JsonSerializable(typeof(TavilyUsageResponse))]
internal partial class TavilyJsonContext : JsonSerializerContext
{
    /// <summary>
    /// The options every Tavily parse uses: the DeepSigma defaults, this context, and numbers accepted as strings
    /// (Tavily's docs show <c>response_time</c> both as a number and as a string).
    /// </summary>
    internal static readonly JsonSerializerOptions JsonOptions = new(Serializer.DefaultJsonOptions)
    {
        TypeInfoResolver = Default,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };
}
