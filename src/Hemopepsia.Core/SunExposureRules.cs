namespace Hemopepsia.Core;

/// <summary>Pure daytime sunlight exposure and protection rules.</summary>
public static class SunExposureRules
{
    public const float CloudProtectionAtFullCoverage = 0.40f;
    public const float RainProtection = 0.40f;
    public const float DeadlandsProtection = 0.80f;

    public static bool IsExposed(
        bool player,
        bool vampire,
        bool alive,
        bool daytime,
        bool outdoors,
        bool sheltered) =>
        player && vampire && alive && daytime && outdoors && !sheltered;

    /// <summary>
    /// Clouds scale their protection with density. Rain and regional
    /// protection are fixed factors; the strongest applicable factor wins.
    /// </summary>
    public static float Protection(float cloudDensity, bool raining, float regionalProtection)
    {
        float cloud = Clamp01(cloudDensity) * CloudProtectionAtFullCoverage;
        float rain = raining ? RainProtection : 0f;
        float region = Clamp01(regionalProtection);
        return MathF.Max(cloud, MathF.Max(rain, region));
    }

    public static float RegionalProtection(string? regionName) =>
        string.Equals(regionName?.Trim(), "Deadlands", StringComparison.OrdinalIgnoreCase)
            ? DeadlandsProtection
            : 0f;

    private static float Clamp01(float value) =>
        float.IsFinite(value) ? Math.Clamp(value, 0f, 1f) : 0f;
}
