using Hemopepsia.Core;
using Xunit;

namespace Hemopepsia.Tests;

public sealed class VampireFeedingRulesTests
{
    [Fact]
    public void FullToLethalDrainTakesTwentySeconds()
    {
        const double capacity = 100.0;
        const double tickSeconds = 1.0 / 30.0;

        double drained = 600 * VampireFeedingRules.BloodDrainPerTick(capacity, tickSeconds);

        Assert.Equal(2.0 * capacity, drained, 6);
        Assert.Equal(10.0, VampireFeedingRules.BloodDrainPerSecond(capacity), 9);
        Assert.Equal(0.0, VampireFeedingRules.NormalizedBlood(-capacity, capacity), 9);
        Assert.Equal(1.0, VampireFeedingRules.NormalizedBlood(capacity, capacity), 9);
    }

    [Fact]
    public void HungerGainsAtTheSameNormalizedRate()
    {
        const double tickSeconds = 1.0 / 30.0;

        double hungerGained = 600 * VampireFeedingRules.HungerGainPerTick(3.0, tickSeconds);

        Assert.Equal(3.0, hungerGained, 9);
        Assert.Equal(0.15, VampireFeedingRules.HungerGainPerTick(3.0, 1.0), 9);
    }
}
