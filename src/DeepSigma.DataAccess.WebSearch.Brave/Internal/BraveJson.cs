using System.Text.Json;
using DeepSigma.DataAccess.Web;

namespace DeepSigma.DataAccess.WebSearch.Brave.Internal;

/// <summary>The JSON options every Brave model is read with: the shared defaults plus the source-generated context.</summary>
internal static class BraveJson
{
    internal static readonly JsonSerializerOptions Options =
        new(Serializer.DefaultJsonOptions) { TypeInfoResolver = BraveJsonContext.Default };
}
