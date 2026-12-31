namespace Hemopepsia.Core;

/// <summary>Pure gates for turning a dead NPC in place.</summary>
public static class VampireTurningRules
{
    /// <summary>50 HUD Hunger points; MedicalState.Hunger uses the 0..3 scale.</summary>
    public const float HungerCost = 0.5f;

    /// <summary>Normal-speed duration of the continuous Hunger drain.</summary>
    public const double RitualSeconds = 20.0;

    /// <summary>Blood points removed from the caster over the same ritual window.</summary>
    public const float BloodCost = 20f;

    public static bool CanPayHunger(float hunger) =>
        float.IsFinite(hunger) && hunger >= HungerCost;

    public static bool CanPayBlood(float blood) =>
        float.IsFinite(blood) && blood >= BloodCost;

    /// <summary>The caster's effective Vampirism level must strictly exceed the target's effective Strength.</summary>
    public static bool CanOverpower(float vampirismLevel, float targetStrength) =>
        float.IsFinite(vampirismLevel)
        && float.IsFinite(targetStrength)
        && vampirismLevel > targetStrength;

    public static double HungerDrainPerSecond => HungerCost / RitualSeconds;

    public static double HungerDrainPerTick(double tickSeconds) =>
        tickSeconds > 0.0 && double.IsFinite(tickSeconds)
            ? Math.Min(HungerCost, HungerDrainPerSecond * tickSeconds)
            : 0.0;

    public static double BloodDrainPerSecond => BloodCost / RitualSeconds;

    public static double BloodDrainPerTick(double tickSeconds) =>
        tickSeconds > 0.0 && double.IsFinite(tickSeconds)
            ? Math.Min(BloodCost, BloodDrainPerSecond * tickSeconds)
            : 0.0;
}
