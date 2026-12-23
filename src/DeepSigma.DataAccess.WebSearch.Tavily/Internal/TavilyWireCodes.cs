using DeepSigma.DataAccess.WebSearch.Abstraction;

namespace DeepSigma.DataAccess.WebSearch.Tavily.Internal;

/// <summary>Maps option enums to Tavily request-body values.</summary>
internal static class TavilyWireCodes
{
    extension(TavilySearchDepth depth)
    {
        /// <summary>The <c>search_depth</c> value: <c>basic</c>, <c>advanced</c>, <c>fast</c> or <c>ultra-fast</c>.</summary>
        public string WireCode => depth switch
        {
            TavilySearchDepth.Basic => "basic",
            TavilySearchDepth.Advanced => "advanced",
            TavilySearchDepth.Fast => "fast",
            TavilySearchDepth.UltraFast => "ultra-fast",
            _ => throw new ArgumentOutOfRangeException(nameof(depth), depth, null),
        };

        /// <summary><see langword="true"/> when Tavily accepts <c>safe_search</c> at this depth (not for fast/ultra-fast).</summary>
        public bool SupportsSafeSearch => depth is TavilySearchDepth.Basic or TavilySearchDepth.Advanced;
    }

    extension(TavilyTopic topic)
    {
        /// <summary>The <c>topic</c> value: <c>general</c>, <c>news</c> or <c>finance</c>.</summary>
        public string WireCode => topic switch
        {
            TavilyTopic.General => "general",
            TavilyTopic.News => "news",
            TavilyTopic.Finance => "finance",
            _ => throw new ArgumentOutOfRangeException(nameof(topic), topic, null),
        };
    }

    extension(TavilyAnswerMode mode)
    {
        /// <summary>The <c>include_answer</c> value: <c>basic</c> or <c>advanced</c>.</summary>
        public string WireCode => mode switch
        {
            TavilyAnswerMode.Basic => "basic",
            TavilyAnswerMode.Advanced => "advanced",
            _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, null),
        };
    }

    extension(TavilyContentFormat format)
    {
        /// <summary>The <c>include_raw_content</c>/<c>format</c> value: <c>markdown</c> or <c>text</c>.</summary>
        public string WireCode => format switch
        {
            TavilyContentFormat.Markdown => "markdown",
            TavilyContentFormat.Text => "text",
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, null),
        };
    }

    extension(TavilyExtractDepth depth)
    {
        /// <summary>The <c>extract_depth</c> value: <c>basic</c> or <c>advanced</c>.</summary>
        public string WireCode => depth switch
        {
            TavilyExtractDepth.Basic => "basic",
            TavilyExtractDepth.Advanced => "advanced",
            _ => throw new ArgumentOutOfRangeException(nameof(depth), depth, null),
        };
    }

    extension(TavilyDomainsMode mode)
    {
        /// <summary>The <c>include_domains_mode</c> value: <c>restrict</c> or <c>prefer</c>.</summary>
        public string WireCode => mode switch
        {
            TavilyDomainsMode.Restrict => "restrict",
            TavilyDomainsMode.Prefer => "prefer",
            _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, null),
        };
    }

    extension(TimeRange range)
    {
        /// <summary>The <c>time_range</c> value: <c>day</c>, <c>week</c>, <c>month</c> or <c>year</c>.</summary>
        public string TavilyCode => range switch
        {
            TimeRange.Day => "day",
            TimeRange.Week => "week",
            TimeRange.Month => "month",
            TimeRange.Year => "year",
            _ => throw new ArgumentOutOfRangeException(nameof(range), range, null),
        };
    }
}
