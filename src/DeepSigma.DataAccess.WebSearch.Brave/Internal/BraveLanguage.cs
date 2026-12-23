namespace DeepSigma.DataAccess.WebSearch.Brave.Internal;

/// <summary>
/// Maps shared ISO codes to Brave's <c>search_lang</c> and <c>country</c> values. Brave uses a few non-ISO
/// language codes (<c>pt-br</c>, <c>pt-pt</c>, <c>zh-hans</c>, <c>zh-hant</c>, <c>nb</c>).
/// </summary>
internal static class BraveLanguage
{
    internal static string? SearchLanguage(string? language, string? country)
    {
        if (string.IsNullOrWhiteSpace(language))
            return null;

        var lang = language.Trim().ToLowerInvariant();
        var region = country?.Trim().ToUpperInvariant();
        return lang switch
        {
            "pt" => region == "BR" ? "pt-br" : "pt-pt",
            "zh" => region is "TW" or "HK" ? "zh-hant" : "zh-hans",
            "no" or "nn" => "nb",
            _ => lang,
        };
    }

    internal static string? Country(string? country)
    {
        if (string.IsNullOrWhiteSpace(country))
            return null;

        var code = country.Trim().ToUpperInvariant();
        return code == "UK" ? "GB" : code;
    }
}
