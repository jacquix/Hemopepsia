using Hemopepsia.Core;
using Xunit;

namespace Hemopepsia.Tests;

public sealed class VampireTurningRulesTests
{
    [Theory]
    [InlineData(0.499f, false)]
    [InlineData(0.5f, true)]
    [InlineData(1f, true)]
    [InlineData(float.NaN, false)]
    public void TurningRequiresTheFullFiftyPointHungerCost(float hunger, bool expected)
    {
        Assert.Equal(expected, VampireTurningRules.CanPayHunger(hunger));
    }

    [Theory]
    [InlineData(50f, 49.999f, true)]
    [InlineData(50f, 50f, false)]
    [InlineData(50f, 50.001f, false)]
    [InlineData(float.NaN, 0f, false)]
    [InlineData(10f, float.NaN, false)]
    public void TurningRequiresStrictlyHigherVampirismThanTargetStrength(
        float vampirism,
        float strength,
        bool expected)
    {
        Assert.Equal(expected, VampireTurningRules.CanOverpower(vampirism, strength));
    }

    [Fact]
    public void HungerDrainOverTwentyNormalSecondsCostsTheFullFiftyPoints()
    {
        double drained = 0.0;
        for (int tick = 0; tick < 600; tick++)
        {
            drained += VampireTurningRules.HungerDrainPerTick(1.0 / 30.0);
        }

        Assert.Equal(VampireTurningRules.HungerCost, drained, 4);
        Assert.Equal(20.0, VampireTurningRules.RitualSeconds, 4);
        Assert.Equal(0.025, VampireTurningRules.HungerDrainPerTick(1.0), 4);
    }
}
