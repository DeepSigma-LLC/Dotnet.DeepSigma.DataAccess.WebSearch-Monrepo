namespace DeepSigma.DataAccess.WebSearch.Brave;

/// <summary>Range checks shared by the parameter records.</summary>
internal static class BraveParameterChecks
{
    internal static int? Range(int? value, int min, int max, string name) =>
        value is null || (value >= min && value <= max)
            ? value
            : throw new ArgumentOutOfRangeException(name, value, $"{name} must be between {min} and {max}.");
}
