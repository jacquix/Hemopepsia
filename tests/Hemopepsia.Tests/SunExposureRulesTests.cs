using Hemopepsia.Core;
using Xunit;

namespace Hemopepsia.Tests;

public sealed class SunExposureRulesTests
{
    [Theory]
    [InlineData(0f, false, 0f, 0f)]
    [InlineData(0.5f, false, 0f, 0.2f)]
    [InlineData(1f, false, 0f, 0.4f)]
    [InlineData(1f, true, 0f, 0.4f)]
    [InlineData(0f, true, 0f, 0.4f)]
    [InlineData(1f, true, 0.8f, 0.8f)]
    [InlineData(0.5f, false, 0.1f, 0.2f)]
    [InlineData(2f, false, 0f, 0.4f)]
    [InlineData(-1f, false, 0f, 0f)]
    public void StrongestProtectionWins(float cloudDensity, bool raining, float regionProtection, float expected)
    {
        Assert.Equal(expected, SunExposureRules.Protection(cloudDensity, raining, regionProtection), 3);
    }

    [Fact]
    public void InvalidFloatInputsDoNotProduceProtection()
    {
        Assert.Equal(0f, SunExposureRules.Protection(float.NaN, false, 0f));
        Assert.Equal(0f, SunExposureRules.Protection(float.PositiveInfinity, false, 0f));
        Assert.Equal(0.4f, SunExposureRules.Protection(0f, true, float.NaN));
        Assert.Equal(1f, SunExposureRules.Protection(0f, false, 2f));
    }

    [Theory]
    [InlineData("Deadlands", 0.8f)]
    [InlineData("deadlands", 0.8f)]
    [InlineData(" Deadlands ", 0.8f)]
    [InlineData("Iron Valleys", 0f)]
    [InlineData("", 0f)]
    [InlineData(null, 0f)]
    public void OnlyDeadlandsHasTheRegionalProtection(string? region, float expected)
    {
        Assert.Equal(expected, SunExposureRules.RegionalProtection(region), 3);
    }

    [Fact]
    public void SunExposureRequiresEveryEligibleCondition()
    {
        Assert.True(Exposed());
        Assert.False(Exposed(player: false));
        Assert.False(Exposed(vampire: false));
        Assert.False(Exposed(alive: false));
        Assert.False(Exposed(daytime: false));
        Assert.False(Exposed(outdoors: false));
        Assert.False(Exposed(sheltered: true));
    }

    private static bool Exposed(
        bool player = true,
        bool vampire = true,
        bool alive = true,
        bool daytime = true,
        bool outdoors = true,
        bool sheltered = false)
    {
        return SunExposureRules.IsExposed(player, vampire, alive, daytime, outdoors, sheltered);
    }
}
