using System.Globalization;

namespace DeepSigma.DataAccess.WebSearch.Brave.Internal;

/// <summary>
/// Builds a relative, percent-encoded endpoint URL such as <c>web/search?q=hello%20world&amp;count=10</c>.
/// Null values are skipped, so callers can add every optional parameter unconditionally.
/// </summary>
/// <param name="endpoint">The endpoint path relative to the API root, e.g. <c>web/search</c>.</param>
internal sealed class BraveUrlBuilder(string endpoint)
{
    private readonly List<string> _parts = [];

    internal BraveUrlBuilder Add(string name, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            _parts.Add($"{name}={Uri.EscapeDataString(value.Trim())}");
        return this;
    }

    internal BraveUrlBuilder Add(string name, int? value) =>
        Add(name, value?.ToString(CultureInfo.InvariantCulture));

    internal BraveUrlBuilder Add(string name, bool? value) =>
        Add(name, value switch { true => "true", false => "false", null => null });

    /// <summary>Adds the parameter once per value (Brave reads repeated <c>goggles</c> as a list).</summary>
    internal BraveUrlBuilder AddEach(string name, IEnumerable<string>? values)
    {
        foreach (var value in values ?? [])
            Add(name, value);
        return this;
    }

    internal string Build() => _parts.Count == 0 ? endpoint : $"{endpoint}?{string.Join("&", _parts)}";

    /// <inheritdoc/>
    public override string ToString() => Build();
}
