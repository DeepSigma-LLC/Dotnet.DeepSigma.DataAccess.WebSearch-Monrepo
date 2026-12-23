namespace DeepSigma.DataAccess.WebSearch.Brave;

/// <summary>
/// Result sections to include in a web search response (Brave's <c>result_filter</c>). Combine with <c>|</c>.
/// </summary>
/// <remarks>
/// Leave the filter unset to get every section your plan allows. Filtering does not change billing (one request is
/// one request), but it keeps responses small.
/// </remarks>
[Flags]
public enum BraveResultFilter
{
    /// <summary>Forum and discussion results (<c>discussions</c>).</summary>
    Discussions = 1 << 0,

    /// <summary>Frequently asked questions (<c>faq</c>).</summary>
    Faq = 1 << 1,

    /// <summary>The entity infobox (<c>infobox</c>).</summary>
    Infobox = 1 << 2,

    /// <summary>News results (<c>news</c>).</summary>
    News = 1 << 3,

    /// <summary>Query metadata (<c>query</c>).</summary>
    Query = 1 << 4,

    /// <summary>Video results (<c>videos</c>).</summary>
    Videos = 1 << 5,

    /// <summary>Web results (<c>web</c>).</summary>
    Web = 1 << 6,

    /// <summary>Local results (<c>locations</c>).</summary>
    Locations = 1 << 7,
}
