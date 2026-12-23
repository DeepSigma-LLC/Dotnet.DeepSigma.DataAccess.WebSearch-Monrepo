using DeepSigma.DataAccess.WebSearch.Abstraction;

namespace DeepSigma.DataAccess.WebSearch.Searxng.Internal;

/// <summary>Maps the shared option enums to SearXNG query-string values.</summary>
internal static class SearxngWireCodes
{
    extension(SafeSearch level)
    {
        /// <summary>The SearXNG <c>safesearch</c> value: <c>0</c>, <c>1</c> or <c>2</c>.</summary>
        public string SearxngCode => level switch
        {
            SafeSearch.Off => "0",
            SafeSearch.Moderate => "1",
            SafeSearch.Strict => "2",
            _ => throw new ArgumentOutOfRangeException(nameof(level), level, null),
        };
    }

    extension(TimeRange range)
    {
        /// <summary>The SearXNG <c>time_range</c> value.</summary>
        public string SearxngCode => range switch
        {
            TimeRange.Day => "day",
            TimeRange.Week => "week",
            TimeRange.Month => "month",
            TimeRange.Year => "year",
            _ => throw new ArgumentOutOfRangeException(nameof(range), range, null),
        };
    }
}
