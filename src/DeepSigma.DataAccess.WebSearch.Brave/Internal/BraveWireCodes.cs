using DeepSigma.DataAccess.WebSearch.Abstraction;

namespace DeepSigma.DataAccess.WebSearch.Brave.Internal;

/// <summary>Maps option enums to Brave query-string values.</summary>
internal static class BraveWireCodes
{
    private static readonly (BraveResultFilter Flag, string Code)[] ResultFilterCodes =
    [
        (BraveResultFilter.Discussions, "discussions"),
        (BraveResultFilter.Faq, "faq"),
        (BraveResultFilter.Infobox, "infobox"),
        (BraveResultFilter.News, "news"),
        (BraveResultFilter.Query, "query"),
        (BraveResultFilter.Videos, "videos"),
        (BraveResultFilter.Web, "web"),
        (BraveResultFilter.Locations, "locations"),
    ];

    extension(SafeSearch level)
    {
        /// <summary>The Brave <c>safesearch</c> value: <c>off</c>, <c>moderate</c> or <c>strict</c>.</summary>
        public string BraveCode => level switch
        {
            SafeSearch.Off => "off",
            SafeSearch.Moderate => "moderate",
            SafeSearch.Strict => "strict",
            _ => throw new ArgumentOutOfRangeException(nameof(level), level, null),
        };

        /// <summary>
        /// The image-search <c>safesearch</c> value. Image search only supports <c>off</c> and <c>strict</c>, so
        /// <see cref="SafeSearch.Moderate"/> becomes <c>strict</c> (the safer choice).
        /// </summary>
        public string BraveImageCode => level switch
        {
            SafeSearch.Off => "off",
            SafeSearch.Moderate or SafeSearch.Strict => "strict",
            _ => throw new ArgumentOutOfRangeException(nameof(level), level, null),
        };
    }

    extension(BraveUnits units)
    {
        /// <summary>The Brave <c>units</c> value: <c>metric</c> or <c>imperial</c>.</summary>
        public string BraveCode => units switch
        {
            BraveUnits.Metric => "metric",
            BraveUnits.Imperial => "imperial",
            _ => throw new ArgumentOutOfRangeException(nameof(units), units, null),
        };
    }

    extension(BraveResultFilter filter)
    {
        /// <summary>The comma-separated Brave <c>result_filter</c> value, e.g. <c>news,web</c>.</summary>
        /// <exception cref="ArgumentOutOfRangeException">The value has no known flags, or has undefined bits set.</exception>
        public string BraveCode
        {
            get
            {
                var codes = ResultFilterCodes.Where(c => filter.HasFlag(c.Flag)).Select(c => c.Code).ToList();
                var known = ResultFilterCodes.Aggregate(0, (all, c) => all | (int)c.Flag);
                if (codes.Count == 0 || ((int)filter & ~known) != 0)
                    throw new ArgumentOutOfRangeException(nameof(filter), filter, "The result filter has no known sections.");
                return string.Join(",", codes);
            }
        }
    }
}
