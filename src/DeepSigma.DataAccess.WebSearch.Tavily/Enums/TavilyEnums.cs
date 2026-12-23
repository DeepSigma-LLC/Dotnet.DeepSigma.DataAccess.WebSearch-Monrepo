namespace DeepSigma.DataAccess.WebSearch.Tavily;

/// <summary>How hard Tavily searches (<c>search_depth</c>), trading latency for relevance.</summary>
public enum TavilySearchDepth
{
    /// <summary><c>basic</c>: balanced relevance and latency, one content snippet per result. 1 credit (Tavily's default).</summary>
    Basic,

    /// <summary><c>advanced</c>: the most relevant results and content chunks, highest latency. 2 credits.</summary>
    Advanced,

    /// <summary><c>fast</c>: lower latency with good relevance. 1 credit. Safe search is not supported.</summary>
    Fast,

    /// <summary><c>ultra-fast</c>: minimal latency, one summary per URL. 1 credit. Safe search is not supported.</summary>
    UltraFast,
}

/// <summary>The kind of search agent Tavily uses (<c>topic</c>).</summary>
public enum TavilyTopic
{
    /// <summary><c>general</c>: broad, general-purpose search (Tavily's default). The only topic that accepts <c>country</c>.</summary>
    General,

    /// <summary><c>news</c>: real-time updates from mainstream media; results carry <c>published_date</c>.</summary>
    News,

    /// <summary><c>finance</c>: financial sources.</summary>
    Finance,
}

/// <summary>How much of an LLM-generated answer Tavily adds to a search (<c>include_answer</c>).</summary>
public enum TavilyAnswerMode
{
    /// <summary><c>basic</c>: a quick answer.</summary>
    Basic,

    /// <summary><c>advanced</c>: a more detailed answer.</summary>
    Advanced,
}

/// <summary>The format of extracted page content (<c>include_raw_content</c> on Search, <c>format</c> on Extract and Crawl).</summary>
public enum TavilyContentFormat
{
    /// <summary><c>markdown</c>: content as Markdown (Tavily's default).</summary>
    Markdown,

    /// <summary><c>text</c>: plain text; may add latency.</summary>
    Text,
}

/// <summary>How thoroughly Tavily extracts page content (<c>extract_depth</c> on Extract and Crawl).</summary>
public enum TavilyExtractDepth
{
    /// <summary><c>basic</c>: 1 credit per 5 successful URLs (Tavily's default).</summary>
    Basic,

    /// <summary><c>advanced</c>: also retrieves tables and embedded content, with higher success; 2 credits per 5 URLs.</summary>
    Advanced,
}

/// <summary>How <see cref="TavilySearchRequest.IncludeDomains"/> is applied (<c>include_domains_mode</c>).</summary>
public enum TavilyDomainsMode
{
    /// <summary><c>restrict</c>: only return results from the included domains (Tavily's default).</summary>
    Restrict,

    /// <summary><c>prefer</c>: boost the included domains but allow others.</summary>
    Prefer,
}
