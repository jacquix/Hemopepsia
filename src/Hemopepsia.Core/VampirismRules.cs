using System.Globalization;

namespace Hemopepsia.Core;

/// <summary>Skill and hunger-tier rules for the Hemopepsia vampirism bonus.</summary>
public static class VampirismRules
{
    public const float FullHunger = 2.0f;
    public const float HalfHunger = 0.9f;
    // On the normal cap-101 curve, three gains from level 0 cross level 1
    // at this amount; two gains do not (0.33555 is the three-gain threshold).
    public const float XpPerNewVictim = 0.336f;

    public static float TierFactor(float hunger)
    {
        if (!float.IsFinite(hunger) || hunger < HalfHunger)
        {
            return 0f;
        }

        return hunger >= FullHunger ? 1f : 0.5f;
    }

    public static float BonusScale(float skillLevel, float hunger) =>
        MathF.Max(0f, float.IsFinite(skillLevel) ? skillLevel : 0f) / 100f * TierFactor(hunger);

    public static string CurrentBonusLine(string statLabel, float skillLevel, float hunger)
    {
        ArgumentNullException.ThrowIfNull(statLabel);
        float percent = BonusScale(skillLevel, hunger) * 100f;
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{statLabel} +{percent:0}%");
    }
}
