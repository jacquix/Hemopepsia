namespace Hemopepsia.Core;

/// <summary>Stable naming and ownership rules for cloned vampire races.</summary>
public static class VampireRaceIdentity
{
    public const string IdPrefix = "hemopepsia.vampire.";
    public const string NameSuffix = " Vampire";

    public static string CloneId(string originalId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(originalId);
        return IsVampireRaceId(originalId) ? originalId : IdPrefix + originalId;
    }

    public static bool IsVampireRaceId(string? raceId) =>
        !string.IsNullOrEmpty(raceId) && raceId.StartsWith(IdPrefix, StringComparison.Ordinal);

    public static string CloneName(string originalName)
    {
        string name = string.IsNullOrWhiteSpace(originalName) ? "Vampire" : originalName.Trim();
        return name.EndsWith(NameSuffix, StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, "Vampire", StringComparison.OrdinalIgnoreCase)
            ? name
            : name + NameSuffix;
    }
}
