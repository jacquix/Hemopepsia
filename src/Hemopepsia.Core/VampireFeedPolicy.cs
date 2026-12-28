using System.Globalization;

namespace Hemopepsia.Core;

/// <summary>The product rules that decide whether a target can be fed from.</summary>
public static class VampireFeedPolicy
{
    public static bool IsEligibleTarget(
        bool organic,
        bool isDead,
        bool animal,
        bool unconscious,
        bool bloodRemaining,
        bool canPickUp,
        bool friendlyOrPlayer)
    {
        if (!organic || friendlyOrPlayer || !bloodRemaining)
        {
            return false;
        }

        if (animal)
        {
            return isDead || unconscious;
        }

        return isDead || canPickUp;
    }

    /// <summary>
    /// Dead organic NPCs and animals always succeed. A living NPC uses the
    /// Kidnap roll only when the game would offer Kidnap; a plain Pick Up is free.
    /// </summary>
    public static bool NeedsKidnapRoll(bool isDead, bool animal, bool kidnapOffered) =>
        !isDead && !animal && kidnapOffered;

    /// <summary>
    /// A feed earns kill credit only when its drain pushes a still-living
    /// target across the lethal boundary. Feeding a corpse earns nothing.
    /// </summary>
    public static bool ShouldCreditDrainKill(bool targetWasDead, float bloodAfter, float capacity) =>
        !targetWasDead && bloodAfter < -capacity;

    /// <summary>The percentage shown beside Feed: the same Kidnap chance when it rolls, else 100%.</summary>
    public static float SuccessChancePercent(bool needsKidnapRoll, float? kidnapChance) =>
        needsKidnapRoll
            ? Math.Clamp(kidnapChance ?? 100f, 0f, 100f)
            : 100f;

    /// <summary>
    /// Encodes the chance in the caption using the context menu's native
    /// chance-column separator and integer format.
    /// </summary>
    public static string CaptionWithChance(bool needsKidnapRoll, float? kidnapChance)
    {
        float chance = SuccessChancePercent(needsKidnapRoll, kidnapChance);
        return "Feed\t" + chance.ToString("0", CultureInfo.InvariantCulture);
    }
}
