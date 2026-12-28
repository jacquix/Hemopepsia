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
    public void HungerGainsAtTheSameNormalizedRate()
    {
        const double tickSeconds = 1.0 / 30.0;

        double hungerGained = 1200 * VampireFeedingRules.HungerGainPerTick(3.0, tickSeconds);

        Assert.Equal(3.0, hungerGained, 9);
        Assert.Equal(0.075, VampireFeedingRules.HungerGainPerTick(3.0, 1.0), 9);
        Assert.Equal(0.075f, VampireFeedingRules.AddHunger(0f, 1.0), 6);
        Assert.Equal(3f, VampireFeedingRules.AddHunger(2.95f, 1.0));
        Assert.Equal(3f, VampireFeedingRules.AddHunger(3f, 1.0));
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
    [InlineData(3f, 10f)]
    [InlineData(3.5f, 10f)]
    public void OnlyAFullHungerBarGivesTheTenfoldHealingRate(float hunger, float expected)
    {
        Assert.Equal(expected, VampireFeedingRules.HealRateMultiplier(hunger));
    }
}
