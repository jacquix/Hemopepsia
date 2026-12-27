using Hemopepsia.Core;
using Xunit;

namespace Hemopepsia.Tests;

public sealed class VampireFeedPolicyTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void LivingOrganicNpcOnlyNeedsToBePickUpAvailable(bool canPickUp, bool kidnapOffered)
    {
        Assert.Equal(canPickUp, Eligible(isDead: false, animal: false, canPickUp: canPickUp));
        Assert.Equal(kidnapOffered, VampireFeedPolicy.NeedsKidnapRoll(isDead: false, animal: false, kidnapOffered: kidnapOffered));
    }

    [Fact]
    public void DeadOrganicNpcAlwaysSucceedsWithoutPickupOrKidnap()
    {
        Assert.True(Eligible(isDead: true, animal: false, canPickUp: false));
        Assert.False(VampireFeedPolicy.NeedsKidnapRoll(isDead: true, animal: false, kidnapOffered: true));
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    [InlineData(true, true, true)]
    public void AnimalsNeedIncapacitationOrDeathAndNeverRoll(bool unconscious, bool dead, bool expected)
    {
        Assert.Equal(expected, Eligible(isDead: dead, animal: true, unconscious: unconscious, canPickUp: false));
        Assert.False(VampireFeedPolicy.NeedsKidnapRoll(isDead: dead, animal: true, kidnapOffered: true));
    }

    [Fact]
    public void OrganicsWithBloodOnlyAndNotFriendlyOrPlayerTargets()
    {
        Assert.False(Eligible(isDead: false, organic: false, canPickUp: true));
        Assert.False(Eligible(isDead: true, organic: false));
        Assert.False(Eligible(isDead: true, organic: true, friendlyOrPlayer: true));
        Assert.False(Eligible(isDead: false, organic: true, canPickUp: true, friendlyOrPlayer: true));
        Assert.False(Eligible(isDead: true, organic: true, bloodRemaining: false));
    }

    private static bool Eligible(
        bool isDead,
        bool organic = true,
        bool animal = false,
        bool unconscious = false,
        bool bloodRemaining = true,
        bool canPickUp = false,
        bool friendlyOrPlayer = false)
    {
        return VampireFeedPolicy.IsEligibleTarget(
            organic,
            isDead,
            animal,
            unconscious,
            bloodRemaining,
            canPickUp,
            friendlyOrPlayer);
    }
}
