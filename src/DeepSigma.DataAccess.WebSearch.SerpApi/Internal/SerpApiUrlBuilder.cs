using System.Globalization;

namespace DeepSigma.DataAccess.WebSearch.SerpApi.Internal;

/// <summary>
/// Builds a percent-encoded SerpApi URL: base address + endpoint + parameters (+ <c>api_key</c> last, when given).
/// Null values are skipped; setting a name twice replaces the earlier value, keeping its position.
/// </summary>
internal sealed class SerpApiUrlBuilder(Uri baseUri, string endpoint, string? apiKey)
{
    /// <summary>The query parameter that carries the key. Reserved: <see cref="Add(string, string?)"/> ignores it.</summary>
    internal const string ApiKeyParameter = "api_key";

    private readonly List<KeyValuePair<string, string>> _parameters = [];

    /// <summary>The parameters added so far, in order (without <c>api_key</c>).</summary>
    internal IReadOnlyList<KeyValuePair<string, string>> Parameters => _parameters;

    internal SerpApiUrlBuilder Add(string name, string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || string.Equals(name, ApiKeyParameter, StringComparison.OrdinalIgnoreCase))
            return this;

        var index = _parameters.FindIndex(p => string.Equals(p.Key, name, StringComparison.Ordinal));
        var pair = KeyValuePair.Create(name, value);
        if (index >= 0)
            _parameters[index] = pair;
        else
            _parameters.Add(pair);
        return this;
    }

    internal SerpApiUrlBuilder Add(string name, int? value) =>
        Add(name, value?.ToString(CultureInfo.InvariantCulture));

    internal SerpApiUrlBuilder Add(string name, bool? value) =>
        Add(name, value is null ? null : value.Value ? "true" : "false");

    internal SerpApiUrlBuilder AddRange(IEnumerable<KeyValuePair<string, string>>? parameters)
    {
        foreach (var (name, value) in parameters ?? [])
            Add(name, value);
        return this;
    }

    /// <summary>The query string without the API key, e.g. for logging.</summary>
    internal string BuildQuery() =>
        string.Join("&", _parameters.Select(p => $"{Uri.EscapeDataString(p.Key)}={Uri.EscapeDataString(p.Value)}"));

    /// <summary>The full request URL, including <c>api_key</c> when a key was given.</summary>
    internal Uri Build()
    {
        var query = BuildQuery();
        if (!string.IsNullOrEmpty(apiKey))
            query = query.Length == 0
                ? $"{ApiKeyParameter}={Uri.EscapeDataString(apiKey)}"
                : $"{query}&{ApiKeyParameter}={Uri.EscapeDataString(apiKey)}";

        var path = query.Length == 0 ? endpoint : $"{endpoint}?{query}";
        return new Uri(baseUri, path);
    }
}
