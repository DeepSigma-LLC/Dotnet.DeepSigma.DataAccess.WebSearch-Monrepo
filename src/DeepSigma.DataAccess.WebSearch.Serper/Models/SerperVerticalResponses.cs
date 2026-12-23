using System.Text.Json.Serialization;

namespace DeepSigma.DataAccess.WebSearch.Serper;

/// <summary>A Google News response (<c>/news</c>).</summary>
public sealed class SerperNewsResponse : SerperResponse
{
    /// <summary>The articles (<c>news</c>). Empty when nothing was found.</summary>
    [JsonPropertyName("news")]
    public List<NewsResult> News { get; set; } = [];
}

/// <summary>A Google Images response (<c>/images</c>).</summary>
public sealed class SerperImagesResponse : SerperResponse
{
    /// <summary>The images (<c>images</c>). Empty when nothing was found.</summary>
    [JsonPropertyName("images")]
    public List<ImageResult> Images { get; set; } = [];
}

/// <summary>A Google Videos response (<c>/videos</c>).</summary>
public sealed class SerperVideosResponse : SerperResponse
{
    /// <summary>The videos (<c>videos</c>). Empty when nothing was found.</summary>
    [JsonPropertyName("videos")]
    public List<VideoResult> Videos { get; set; } = [];
}

/// <summary>A Google Places response (<c>/places</c>).</summary>
public sealed class SerperPlacesResponse : SerperResponse
{
    /// <summary>The places (<c>places</c>). Empty when nothing was found.</summary>
    [JsonPropertyName("places")]
    public List<PlaceResult> Places { get; set; } = [];
}

/// <summary>A Google Shopping response (<c>/shopping</c>).</summary>
public sealed class SerperShoppingResponse : SerperResponse
{
    /// <summary>The products (<c>shopping</c>). Empty when nothing was found.</summary>
    [JsonPropertyName("shopping")]
    public List<ShoppingResult> Shopping { get; set; } = [];
}

/// <summary>A Google Scholar response (<c>/scholar</c>).</summary>
public sealed class SerperScholarResponse : SerperResponse
{
    /// <summary>The papers (<c>organic</c>). Empty when nothing was found.</summary>
    [JsonPropertyName("organic")]
    public List<ScholarResult> Organic { get; set; } = [];
}

/// <summary>A Google autocomplete response (<c>/autocomplete</c>).</summary>
public sealed class SerperAutocompleteResponse : SerperResponse
{
    /// <summary>The suggestions (<c>suggestions</c>), in Google's order.</summary>
    [JsonPropertyName("suggestions")]
    public List<AutocompleteSuggestion> Suggestions { get; set; } = [];
}
