using System.Collections.Frozen;

namespace DeepSigma.DataAccess.WebSearch.Tavily;

/// <summary>
/// Converts ISO 3166-1 alpha-2 country codes to the lowercase English country names Tavily's <c>country</c>
/// parameter expects (e.g. <c>US</c> → <c>united states</c>).
/// </summary>
/// <remarks>
/// The table holds the 166 countries Tavily's API reference lists (checked 2026-12-23). Codes for countries Tavily
/// does not support return <see langword="null"/>. <c>UK</c> is accepted as an alias of <c>GB</c>.
/// </remarks>
public static class TavilyCountries
{
    private static readonly FrozenDictionary<string, string> ByIsoCode = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["AD"] = "andorra",
        ["AE"] = "united arab emirates",
        ["AF"] = "afghanistan",
        ["AL"] = "albania",
        ["AM"] = "armenia",
        ["AO"] = "angola",
        ["AR"] = "argentina",
        ["AT"] = "austria",
        ["AU"] = "australia",
        ["AZ"] = "azerbaijan",
        ["BA"] = "bosnia and herzegovina",
        ["BB"] = "barbados",
        ["BD"] = "bangladesh",
        ["BE"] = "belgium",
        ["BF"] = "burkina faso",
        ["BG"] = "bulgaria",
        ["BH"] = "bahrain",
        ["BI"] = "burundi",
        ["BJ"] = "benin",
        ["BN"] = "brunei",
        ["BO"] = "bolivia",
        ["BR"] = "brazil",
        ["BS"] = "bahamas",
        ["BT"] = "bhutan",
        ["BW"] = "botswana",
        ["BY"] = "belarus",
        ["BZ"] = "belize",
        ["CA"] = "canada",
        ["CF"] = "central african republic",
        ["CG"] = "congo",
        ["CH"] = "switzerland",
        ["CL"] = "chile",
        ["CM"] = "cameroon",
        ["CN"] = "china",
        ["CO"] = "colombia",
        ["CR"] = "costa rica",
        ["CU"] = "cuba",
        ["CV"] = "cape verde",
        ["CY"] = "cyprus",
        ["CZ"] = "czech republic",
        ["DE"] = "germany",
        ["DJ"] = "djibouti",
        ["DK"] = "denmark",
        ["DO"] = "dominican republic",
        ["DZ"] = "algeria",
        ["EC"] = "ecuador",
        ["EE"] = "estonia",
        ["EG"] = "egypt",
        ["ER"] = "eritrea",
        ["ES"] = "spain",
        ["ET"] = "ethiopia",
        ["FI"] = "finland",
        ["FJ"] = "fiji",
        ["FR"] = "france",
        ["GA"] = "gabon",
        ["GB"] = "united kingdom",
        ["GE"] = "georgia",
        ["GH"] = "ghana",
        ["GM"] = "gambia",
        ["GN"] = "guinea",
        ["GQ"] = "equatorial guinea",
        ["GR"] = "greece",
        ["GT"] = "guatemala",
        ["HN"] = "honduras",
        ["HR"] = "croatia",
        ["HT"] = "haiti",
        ["HU"] = "hungary",
        ["ID"] = "indonesia",
        ["IE"] = "ireland",
        ["IL"] = "israel",
        ["IN"] = "india",
        ["IQ"] = "iraq",
        ["IR"] = "iran",
        ["IS"] = "iceland",
        ["IT"] = "italy",
        ["JM"] = "jamaica",
        ["JO"] = "jordan",
        ["JP"] = "japan",
        ["KE"] = "kenya",
        ["KG"] = "kyrgyzstan",
        ["KH"] = "cambodia",
        ["KM"] = "comoros",
        ["KP"] = "north korea",
        ["KR"] = "south korea",
        ["KW"] = "kuwait",
        ["KZ"] = "kazakhstan",
        ["LB"] = "lebanon",
        ["LI"] = "liechtenstein",
        ["LK"] = "sri lanka",
        ["LR"] = "liberia",
        ["LS"] = "lesotho",
        ["LT"] = "lithuania",
        ["LU"] = "luxembourg",
        ["LV"] = "latvia",
        ["LY"] = "libya",
        ["MA"] = "morocco",
        ["MC"] = "monaco",
        ["MD"] = "moldova",
        ["ME"] = "montenegro",
        ["MG"] = "madagascar",
        ["MK"] = "north macedonia",
        ["ML"] = "mali",
        ["MM"] = "myanmar",
        ["MN"] = "mongolia",
        ["MR"] = "mauritania",
        ["MT"] = "malta",
        ["MU"] = "mauritius",
        ["MV"] = "maldives",
        ["MW"] = "malawi",
        ["MX"] = "mexico",
        ["MY"] = "malaysia",
        ["MZ"] = "mozambique",
        ["NA"] = "namibia",
        ["NE"] = "niger",
        ["NG"] = "nigeria",
        ["NI"] = "nicaragua",
        ["NL"] = "netherlands",
        ["NO"] = "norway",
        ["NP"] = "nepal",
        ["NZ"] = "new zealand",
        ["OM"] = "oman",
        ["PA"] = "panama",
        ["PE"] = "peru",
        ["PG"] = "papua new guinea",
        ["PH"] = "philippines",
        ["PK"] = "pakistan",
        ["PL"] = "poland",
        ["PT"] = "portugal",
        ["PY"] = "paraguay",
        ["QA"] = "qatar",
        ["RO"] = "romania",
        ["RS"] = "serbia",
        ["RU"] = "russia",
        ["RW"] = "rwanda",
        ["SA"] = "saudi arabia",
        ["SD"] = "sudan",
        ["SE"] = "sweden",
        ["SG"] = "singapore",
        ["SI"] = "slovenia",
        ["SK"] = "slovakia",
        ["SN"] = "senegal",
        ["SO"] = "somalia",
        ["SS"] = "south sudan",
        ["SV"] = "el salvador",
        ["SY"] = "syria",
        ["TD"] = "chad",
        ["TG"] = "togo",
        ["TH"] = "thailand",
        ["TJ"] = "tajikistan",
        ["TM"] = "turkmenistan",
        ["TN"] = "tunisia",
        ["TR"] = "turkey",
        ["TT"] = "trinidad and tobago",
        ["TW"] = "taiwan",
        ["TZ"] = "tanzania",
        ["UA"] = "ukraine",
        ["UG"] = "uganda",
        ["US"] = "united states",
        ["UY"] = "uruguay",
        ["UZ"] = "uzbekistan",
        ["VE"] = "venezuela",
        ["VN"] = "vietnam",
        ["YE"] = "yemen",
        ["ZA"] = "south africa",
        ["ZM"] = "zambia",
        ["ZW"] = "zimbabwe",
        ["UK"] = "united kingdom",
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    private static readonly FrozenSet<string> Names = ByIsoCode.Values.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>Every country name Tavily accepts, lowercase.</summary>
    public static IReadOnlyCollection<string> SupportedNames => Names;

    /// <summary>The Tavily country name for an ISO 3166-1 alpha-2 code, or <see langword="null"/> when Tavily does not support it.</summary>
    /// <param name="isoCode">A two-letter code such as <c>US</c> or <c>de</c> (case-insensitive).</param>
    public static string? FromIsoCode(string? isoCode) =>
        isoCode is not null && ByIsoCode.TryGetValue(isoCode.Trim(), out var name) ? name : null;

    /// <summary>
    /// Resolves an ISO code or a country name to the value Tavily expects, or <see langword="null"/> when it is
    /// neither a supported code nor a supported name.
    /// </summary>
    /// <param name="country">An ISO 3166-1 alpha-2 code (<c>US</c>) or a Tavily country name (<c>United States</c>).</param>
    public static string? Resolve(string? country)
    {
        if (string.IsNullOrWhiteSpace(country))
            return null;
        var value = country.Trim();
        return FromIsoCode(value) ?? (Names.Contains(value) ? value.ToLowerInvariant() : null);
    }
}
