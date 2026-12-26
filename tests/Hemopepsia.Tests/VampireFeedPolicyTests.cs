using Hemopepsia.Core;
using Xunit;

namespace Hemopepsia.Tests;

public sealed class VampireFeedPolicyTests
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void LivingOrganicNpcUsesTheKidnapGate(bool kidnapAvailable, bool expected)
    {
        Assert.Equal(expected, Eligible(isDead: false, animal: false, kidnapAvailable: kidnapAvailable));
        Assert.True(VampireFeedPolicy.NeedsKidnapRoll(isDead: false, animal: false));
    }

    [Fact]
    public void DeadOrganicNpcAlwaysSucceedsWithoutKidnap()
    {
        Assert.True(Eligible(isDead: true, animal: false, kidnapAvailable: false));
        Assert.False(VampireFeedPolicy.NeedsKidnapRoll(isDead: true, animal: false));
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    [InlineData(true, true, true)]
    public void AnimalsNeedIncapacitationOrDeathAndNeverRoll(bool unconscious, bool dead, bool expected)
    {
        Assert.Equal(expected, Eligible(isDead: dead, animal: true, unconscious: unconscious, kidnapAvailable: false));
        Assert.False(VampireFeedPolicy.NeedsKidnapRoll(isDead: dead, animal: true));
    }

    [Fact]
    public void OrganicsWithBloodOnlyAndNotPlayerTargets()
    {
        Assert.False(Eligible(isDead: false, organic: false, kidnapAvailable: true));
        Assert.False(Eligible(isDead: true, organic: false));
        Assert.False(Eligible(isDead: true, organic: true, playerTarget: true));
        Assert.False(Eligible(isDead: true, organic: true, bloodRemaining: false));
    }

    private static bool Eligible(
        bool isDead,
        bool organic = true,
        bool animal = false,
        bool unconscious = false,
        bool bloodRemaining = true,
        bool kidnapAvailable = false,
        bool playerTarget = false)
    {
        return VampireFeedPolicy.IsEligibleTarget(
            organic,
            isDead,
            animal,
            unconscious,
            bloodRemaining,
            kidnapAvailable,
            playerTarget);
    }
}
