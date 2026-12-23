using DeepSigma.DataAccess.WebSearch.Abstraction;

namespace DeepSigma.DataAccess.WebSearch.SerpApi.Internal;

/// <summary>Maps option enums to SerpApi query-string values.</summary>
internal static class SerpApiWireCodes
{
    extension(SafeSearch level)
    {
        /// <summary>The SerpApi/Google <c>safe</c> value: <c>off</c>, or <c>active</c> for Moderate and Strict.</summary>
        public string SerpApiCode => level switch
        {
            SafeSearch.Off => "off",
            SafeSearch.Moderate => "active",
            SafeSearch.Strict => "active",
            _ => throw new ArgumentOutOfRangeException(nameof(level), level, null),
        };
    }

    extension(TimeRange range)
    {
        /// <summary>The Google <c>tbs</c> value: <c>qdr:d</c>, <c>qdr:w</c>, <c>qdr:m</c> or <c>qdr:y</c>.</summary>
        public string SerpApiCode => range switch
        {
            TimeRange.Day => "qdr:d",
            TimeRange.Week => "qdr:w",
            TimeRange.Month => "qdr:m",
            TimeRange.Year => "qdr:y",
            _ => throw new ArgumentOutOfRangeException(nameof(range), range, null),
        };
    }

    extension(SerpApiDevice device)
    {
        /// <summary>The SerpApi <c>device</c> value: <c>desktop</c>, <c>tablet</c> or <c>mobile</c>.</summary>
        public string SerpApiCode => device switch
        {
            SerpApiDevice.Desktop => "desktop",
            SerpApiDevice.Tablet => "tablet",
            SerpApiDevice.Mobile => "mobile",
            _ => throw new ArgumentOutOfRangeException(nameof(device), device, null),
        };
    }
}
