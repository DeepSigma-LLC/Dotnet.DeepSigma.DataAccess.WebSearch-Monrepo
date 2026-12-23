using DeepSigma.DataAccess.WebSearch.Abstraction;

namespace DeepSigma.DataAccess.WebSearch.Serper.Internal;

/// <summary>Maps option enums to Serper request values.</summary>
internal static class SerperWireCodes
{
    extension(TimeRange range)
    {
        /// <summary>The Google <c>tbs</c> value: <c>qdr:d</c>, <c>qdr:w</c>, <c>qdr:m</c> or <c>qdr:y</c>.</summary>
        public string SerperCode => range switch
        {
            TimeRange.Day => "qdr:d",
            TimeRange.Week => "qdr:w",
            TimeRange.Month => "qdr:m",
            TimeRange.Year => "qdr:y",
            _ => throw new ArgumentOutOfRangeException(nameof(range), range, null),
        };
    }

    extension(SerperTimeRange range)
    {
        /// <summary>The Google <c>tbs</c> value: <c>qdr:h</c>, <c>qdr:d</c>, <c>qdr:w</c>, <c>qdr:m</c> or <c>qdr:y</c>.</summary>
        public string SerperCode => range switch
        {
            SerperTimeRange.Hour => "qdr:h",
            SerperTimeRange.Day => "qdr:d",
            SerperTimeRange.Week => "qdr:w",
            SerperTimeRange.Month => "qdr:m",
            SerperTimeRange.Year => "qdr:y",
            _ => throw new ArgumentOutOfRangeException(nameof(range), range, null),
        };
    }
}
