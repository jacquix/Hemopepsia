namespace Hemopepsia.Core;

/// <summary>
/// Pure conversion rules for the planned blood-for-hunger replacement.
/// A full-to-lethal feed spans 2C (blood at +C down to -C). Blood drains at the
/// fixed historic reference rate of 5 points/second (100 blood pool, 40 s).
/// </summary>
public static class VampireFeedingRules
{
    public const double ReferenceBloodPool = 100.0;
    public const double BloodPointsPerSecond = 5.0;
    public const double ReferenceFullDrainSeconds = ReferenceBloodPool * 2.0 / BloodPointsPerSecond;
    public const float MaxHunger = 3.0f;
    public const float BaseFullHungerHealMultiplier = 20.0f;
    public const float FullHungerHealSkillDivisor = 3.0f;
    public const float HungerPerBloodPoint = 0.01f;

    public static double BloodPoolSpan(double bloodCapacity) => bloodCapacity * 2.0;

    public static double BloodDrainPerTick(double tickSeconds) =>
        tickSeconds > 0.0 && double.IsFinite(tickSeconds)
            ? BloodPointsPerSecond * tickSeconds
            : 0.0;

    public static double NormalizedBlood(double blood, double bloodCapacity) =>
        (blood + bloodCapacity) / BloodPoolSpan(bloodCapacity);

    public static bool HasBloodRemaining(double blood, double bloodCapacity) =>
        bloodCapacity > 0.0 && blood > -bloodCapacity;

    /// <summary>
    /// One target-blood point restores one HUD hunger point: HUD hunger is
    /// MedicalState.Hunger times 100, so the internal gain is blood x 0.01.
    /// </summary>
    public static float AddHungerForBlood(float currentHunger, double bloodConsumed)
    {
        double current = float.IsFinite(currentHunger) ? Math.Max(0.0, currentHunger) : 0.0;
        double blood = double.IsFinite(bloodConsumed) ? Math.Max(0.0, bloodConsumed) : 0.0;
        double next = current + blood * HungerPerBloodPoint;
        return (float)Math.Min(MaxHunger, next);
    }

    public static bool IsFullHunger(float hunger) => hunger >= MaxHunger;

    /// <summary>
    /// Feeding while full restores at 20 + (Vampirism skill / 3) times the
    /// native healing rate. A missing or invalid skill contributes zero.
    /// </summary>
    public static float HealRateMultiplier(float hunger, float vampirismSkill)
    {
        if (!IsFullHunger(hunger))
        {
            return 1.0f;
        }

        float skill = float.IsFinite(vampirismSkill) ? MathF.Max(0f, vampirismSkill) : 0f;
        return BaseFullHungerHealMultiplier + skill / FullHungerHealSkillDivisor;
    }
}
