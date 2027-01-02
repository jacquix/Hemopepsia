using Hemopepsia.Core;
using Xunit;

namespace Hemopepsia.Tests;

public sealed class VampireFeedingRulesTests
{
    [Fact]
    public void FullToLethalDrainTakesFortySeconds()
    {
        const double capacity = 100.0;
        const double tickSeconds = 1.0 / 30.0;

        double drained = 1200 * VampireFeedingRules.BloodDrainPerTick(tickSeconds);

        Assert.Equal(2.0 * capacity, drained, 6);
        Assert.Equal(5.0, VampireFeedingRules.BloodPointsPerSecond, 9);
        Assert.Equal(0.0, VampireFeedingRules.NormalizedBlood(-capacity, capacity), 9);
        Assert.Equal(1.0, VampireFeedingRules.NormalizedBlood(capacity, capacity), 9);
    }

    [Fact]
    public void HungerGainsFromActualConsumedBloodAtOneHudPointPerBloodPoint()
    {
        Assert.Equal(0.1f, VampireFeedingRules.AddHungerForBlood(0f, 10.0), 5);
        Assert.Equal(3f, VampireFeedingRules.AddHungerForBlood(2.95f, 100.0));
        Assert.Equal(3f, VampireFeedingRules.AddHungerForBlood(3f, 1.0));
        Assert.Equal(0.01f, VampireFeedingRules.AddHungerForBlood(float.NaN, 1.0), 5);
    }

    [Fact]
    public void BloodDrainsAtAFixedFivePointsPerSecondForEveryPoolSize()
    {
        const double tickSeconds = 1.0 / 30.0;
        double perTick = VampireFeedingRules.BloodDrainPerTick(tickSeconds);
        Assert.Equal(5.0 / 30.0, perTick, 9);
        Assert.Equal(5.0, VampireFeedingRules.BloodDrainPerTick(1.0), 9);
        Assert.Equal(0.0, VampireFeedingRules.BloodDrainPerTick(-1.0), 9);
        Assert.Equal(40.0, VampireFeedingRules.BloodPoolSpan(100.0) / VampireFeedingRules.BloodPointsPerSecond, 6);
        Assert.Equal(20.0, VampireFeedingRules.BloodPoolSpan(50.0) / VampireFeedingRules.BloodPointsPerSecond, 6);
        Assert.Equal(100.0, VampireFeedingRules.BloodPoolSpan(250.0) / VampireFeedingRules.BloodPointsPerSecond, 6);
    }

    [Fact]
    public void ABiggerBloodPoolStillRestoresMoreHungerOverItsFullDrain()
    {
        Assert.True(
            VampireFeedingRules.AddHungerForBlood(0f, VampireFeedingRules.BloodPoolSpan(250.0))
            > VampireFeedingRules.AddHungerForBlood(0f, VampireFeedingRules.BloodPoolSpan(50.0)));
        Assert.Equal(1.0f, VampireFeedingRules.AddHungerForBlood(0f, VampireFeedingRules.BloodPoolSpan(50.0)), 5);
    }

    [Fact]
    public void BloodRemainsAvailableUntilTheLethalBoundary()
    {
        Assert.True(VampireFeedingRules.HasBloodRemaining(100, 100));
        Assert.True(VampireFeedingRules.HasBloodRemaining(0, 100));
        Assert.True(VampireFeedingRules.HasBloodRemaining(-99.99, 100));
        Assert.False(VampireFeedingRules.HasBloodRemaining(-100, 100));
        Assert.False(VampireFeedingRules.HasBloodRemaining(-100.01, 100));
        Assert.False(VampireFeedingRules.HasBloodRemaining(1, 0));
    }

    [Theory]
    [InlineData(0f, 100f, 1f)]
    [InlineData(2.99f, 100f, 1f)]
    [InlineData(3f, 0f, 20f)]
    [InlineData(3f, 30f, 30f)]
    [InlineData(3f, 90f, 50f)]
    [InlineData(3.5f, 100f, 53.333332f)]
    public void FullHungerHealRateIsTwentyPlusVampirismSkillDividedByThree(
        float hunger,
        float vampirismSkill,
        float expected)
    {
        Assert.Equal(expected, VampireFeedingRules.HealRateMultiplier(hunger, vampirismSkill), 5);
    }

    [Fact]
    public void InvalidOrNegativeVampirismSkillDoesNotLowerTheBaseFullHungerMultiplier()
    {
        Assert.Equal(20f, VampireFeedingRules.HealRateMultiplier(3f, float.NaN));
        Assert.Equal(20f, VampireFeedingRules.HealRateMultiplier(3f, -30f));
    }
}
