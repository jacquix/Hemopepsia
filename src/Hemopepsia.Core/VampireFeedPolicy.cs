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
}
