using Hemopepsia.Core;
using Xunit;

namespace Hemopepsia.Tests;

public sealed class VampirismRulesTests
{
    [Theory]
    [InlineData(-1f, 0f)]
    [InlineData(0f, 0f)]
    [InlineData(0.899f, 0f)]
    [InlineData(0.9f, 0.5f)]
    [InlineData(1.99f, 0.5f)]
    [InlineData(2f, 1f)]
    [InlineData(3f, 1f)]
    public void HungerTierMatchesTheAgreedThresholds(float hunger, float expected)
    {
        Assert.Equal(expected, VampirismRules.TierFactor(hunger), 3);
    }

    [Fact]
    public void NonFiniteHungerGivesNoTier()
    {
        Assert.Equal(0f, VampirismRules.TierFactor(float.NaN));
        Assert.Equal(0f, VampirismRules.TierFactor(float.PositiveInfinity));
        Assert.Equal(0f, VampirismRules.BonusScale(50f, float.NaN));
    }

    [Theory]
    [InlineData(0f, 3f, 0f)]
    [InlineData(50f, 2f, 0.5f)]
    [InlineData(50f, 1f, 0.25f)]
    [InlineData(40f, 0.9f, 0.2f)]
    [InlineData(100f, 3f, 1f)]
    [InlineData(-10f, 3f, 0f)]
    public void SkillLevelBecomesAPercentageScale(float level, float hunger, float expected)
    {
        Assert.Equal(expected, VampirismRules.BonusScale(level, hunger), 3);
    }

    [Fact]
    public void ThreeNewVictimsAtLevelZeroGiveOneSkillLevel()
    {
        float level = 0f;
        for (int i = 0; i < 2; i++)
        {
            level += VampirismRules.XpPerNewVictim * MathF.Pow((101f - level) / 101f, 2f);
        }
        Assert.True(level < 1f, $"level after two gains was {level:R}");
        for (int i = 0; i < 1; i++)
        {
            level += VampirismRules.XpPerNewVictim * MathF.Pow((101f - level) / 101f, 2f);
        }

        Assert.True(level >= 1f, $"level after three gains was {level:R}");
    }

    [Theory]
    [InlineData("Strength", 4f, 2f, "Strength +4%")]
    [InlineData("Toughness", 4f, 1f, "Toughness +2%")]
    [InlineData("Dexterity", 4f, 0.5f, "Dexterity +0%")]
    [InlineData("Perception", 0f, 3f, "Perception +0%")]
    [InlineData("Melee attack", 2.5f, 3f, "Melee attack +3%")]
    public void ProfileBonusLineShowsTheCurrentPercent(string label, float level, float hunger, string expected)
    {
        Assert.Equal(expected, VampirismRules.CurrentBonusLine(label, level, hunger));
    }
}
