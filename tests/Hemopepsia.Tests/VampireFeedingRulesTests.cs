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

        double drained = 1200 * VampireFeedingRules.BloodDrainPerTick(capacity, tickSeconds);

        Assert.Equal(2.0 * capacity, drained, 6);
        Assert.Equal(5.0, VampireFeedingRules.BloodDrainPerSecond(capacity), 9);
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
    public void ABiggerBloodPoolRestoresMoreHungerPerSecond()
    {
        const double tickSeconds = 1.0 / 30.0;
        double smallBlood = VampireFeedingRules.BloodDrainPerTick(50.0, tickSeconds);
        double largeBlood = VampireFeedingRules.BloodDrainPerTick(250.0, tickSeconds);

        Assert.True(largeBlood > smallBlood);
        Assert.True(
            VampireFeedingRules.AddHungerForBlood(0f, largeBlood)
            > VampireFeedingRules.AddHungerForBlood(0f, smallBlood));
        Assert.Equal(1.0f, VampireFeedingRules.AddHungerForBlood(0f, 2.0 * 50.0), 5);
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
    [InlineData(0f, 1f)]
    [InlineData(2.99f, 1f)]
    [InlineData(3f, 20f)]
    [InlineData(3.5f, 20f)]
    public void OnlyAFullHungerBarGivesTheTwentyfoldHealingRate(float hunger, float expected)
    {
        Assert.Equal(expected, VampireFeedingRules.HealRateMultiplier(hunger));
    }
}
