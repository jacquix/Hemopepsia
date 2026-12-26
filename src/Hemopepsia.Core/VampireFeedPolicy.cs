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
        bool kidnapAvailable,
        bool playerTarget)
    {
        if (!organic || playerTarget || !bloodRemaining)
        {
            return false;
        }

        if (animal)
        {
            return isDead || unconscious;
        }

        return isDead || kidnapAvailable;
    }

    /// <summary>Dead organic NPCs and animals always succeed; living NPCs use the Kidnap roll.</summary>
    public static bool NeedsKidnapRoll(bool isDead, bool animal) => !isDead && !animal;
}
