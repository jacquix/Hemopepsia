using System.Globalization;

namespace Hemopepsia.Core;

/// <summary>The product rules that decide whether a target can be fed from.</summary>
public static class VampireFeedPolicy
{
    /// <summary>The HUD Hunger threshold (220 = internal 2.2) for starting automatic feeding.</summary>
    public const float AutomaticFeedBelowHunger = 2.2f;

    /// <summary>How far from the inactive vampire automatic feeding looks for a legal target.</summary>
    public const float AutomaticFeedSearchRadius = 100f;

    /// <summary>Internal Hunger threshold (250 HUD) for a permanent Feed job.</summary>
    public const float PermanentFeedBelowHunger = 2.5f;

    public static bool ShouldSeekAutomaticFeed(float hunger) =>
        float.IsFinite(hunger) && hunger < AutomaticFeedBelowHunger;

    /// <summary>
    /// A user-owned job-list Feed entry feeds whenever any body part is below
    /// full health, blood is below full, or HUD Hunger is below 250.
    /// </summary>
    public static bool ShouldRunPermanentFeed(
        float hunger,
        bool anyBodyPartBelowFull,
        bool bloodBelowFull) =>
        anyBodyPartBelowFull
        || bloodBelowFull
        || (float.IsFinite(hunger) && hunger < PermanentFeedBelowHunger);

    /// <summary>
    /// Automatic feeding ranks all viable targets by the blood still available
    /// down to the lethal boundary, then prefers the nearer target and the lower
    /// character slot when pools tie.
    /// </summary>
    public static bool IsBetterAutomaticTarget(
        double candidateBloodPool,
        float candidateDistanceSquared,
        int candidateSlot,
        double bestBloodPool,
        float bestDistanceSquared,
        int bestSlot)
    {
        if (candidateBloodPool != bestBloodPool)
        {
            return candidateBloodPool > bestBloodPool;
        }
        if (candidateDistanceSquared != bestDistanceSquared)
        {
            return candidateDistanceSquared < bestDistanceSquared;
        }
        return candidateSlot < bestSlot;
    }

    public static bool IsEligibleTarget(
        bool organic,
        bool isDead,
        bool animal,
        bool unconscious,
        bool bloodRemaining,
        bool canPickUp,
        bool friendlyOrPlayer,
        bool inPlayerOwnedCage = false)
    {
        // Top-priority exclusions: friendly/player characters and non-organics
        // are never feeding targets, regardless of imprisonment or state.
        if (!organic || friendlyOrPlayer || !bloodRemaining)
        {
            return false;
        }

        if (inPlayerOwnedCage)
        {
            return true;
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

    /// <summary>The mod's presentation label for a validated lethal vampire feed.</summary>
    public const string FatalVampireBiteLabel = "Fatal vampire bite";

    /// <summary>The notice text for a character killed by a validated lethal vampire feed.</summary>
    public static string FatalVampireBiteDeathMessage(string name) =>
        $"{name} has died from a fatal vampire bite.";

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
