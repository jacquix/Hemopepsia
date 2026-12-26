namespace Hemopepsia.Core;

/// <summary>
/// Pure conversion rules for the planned blood-for-hunger replacement.
/// A full-to-lethal feed spans 2C (blood at +C down to -C) and is intended to
/// take 20 seconds; hunger gains the same normalized percentage as blood lost.
/// </summary>
public static class VampireFeedingRules
{
    public const double FullDrainSeconds = 20.0;
    public const double NormalizedDrainPerSecond = 1.0 / FullDrainSeconds;

    public static double BloodPoolSpan(double bloodCapacity) => bloodCapacity * 2.0;

    public static double BloodDrainPerSecond(double bloodCapacity) =>
        BloodPoolSpan(bloodCapacity) * NormalizedDrainPerSecond;

    public static double BloodDrainPerTick(double bloodCapacity, double tickSeconds) =>
        BloodDrainPerSecond(bloodCapacity) * tickSeconds;

    public static double HungerGainPerTick(double fullHunger, double tickSeconds) =>
        fullHunger * NormalizedDrainPerSecond * tickSeconds;

    public static double NormalizedBlood(double blood, double bloodCapacity) =>
        (blood + bloodCapacity) / BloodPoolSpan(bloodCapacity);
}
