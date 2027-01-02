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

    [Theory]
    [InlineData(false, false, false, true)]
    [InlineData(true, false, true, false)]
    [InlineData(false, true, true, false)]
    [InlineData(true, true, false, true)]
    public void OwnedCagePrisonersAreValidBloodBags(
        bool dead,
        bool unconscious,
        bool friendlyOrPlayer,
        bool expected)
    {
        Assert.Equal(
            expected,
            Eligible(
                isDead: dead,
                unconscious: unconscious,
                friendlyOrPlayer: friendlyOrPlayer,
                inPlayerOwnedCage: true));
    }

    [Fact]
    public void TopPriorityExclusionsOverrideOwnedCageEligibility()
    {
        Assert.False(Eligible(isDead: true, organic: false, inPlayerOwnedCage: true));
        Assert.False(Eligible(isDead: true, friendlyOrPlayer: true, inPlayerOwnedCage: true));
        Assert.False(Eligible(isDead: true, bloodRemaining: false, inPlayerOwnedCage: true));
        Assert.False(Eligible(isDead: true, organic: false, friendlyOrPlayer: true, inPlayerOwnedCage: true));
    }

    [Theory]
    [InlineData(true, 37.6f, "Feed\t38")]
    [InlineData(true, 0f, "Feed\t0")]
    [InlineData(true, 100f, "Feed\t100")]
    [InlineData(true, null, "Feed\t100")]
    [InlineData(false, 25f, "Feed\t100")]
    public void FeedCaptionShowsTheSameNativeChanceColumn(bool needsKidnapRoll, float? kidnapChance, string expected)
    {
        Assert.Equal(expected, VampireFeedPolicy.CaptionWithChance(needsKidnapRoll, kidnapChance));
    }

    [Fact]
    public void FeedChanceIsClampedToTheNativeColumnRange()
    {
        Assert.Equal(0f, VampireFeedPolicy.SuccessChancePercent(true, -10f));
        Assert.Equal(100f, VampireFeedPolicy.SuccessChancePercent(true, 120f));
        Assert.Equal(100f, VampireFeedPolicy.SuccessChancePercent(false, 0f));
    }

    [Theory]
    [InlineData(false, -101f, 100f, true)]
    [InlineData(false, -100f, 100f, false)]
    [InlineData(false, -99f, 100f, false)]
    [InlineData(true, -101f, 100f, false)]
    public void OnlyLivingTargetsCrossingTheLethalBoundaryEarnDrainKillCredit(
        bool targetWasDead,
        float bloodAfter,
        float capacity,
        bool expected)
    {
        Assert.Equal(
            expected,
            VampireFeedPolicy.ShouldCreditDrainKill(targetWasDead, bloodAfter, capacity));
    }

    [Fact]
    public void FatalVampireBitePresentationNamesTheValidatedKill()
    {
        Assert.Equal("Fatal vampire bite", VampireFeedPolicy.FatalVampireBiteLabel);
        Assert.Equal(
            "Opportunix has died from a fatal vampire bite.",
            VampireFeedPolicy.FatalVampireBiteDeathMessage("Opportunix"));
    }

    [Theory]
    [InlineData(2.199f, true)]
    [InlineData(2.2f, false)]
    [InlineData(2.201f, false)]
    [InlineData(3f, false)]
    [InlineData(float.NaN, false)]
    public void AutomaticFeedingStartsOnlyBelowTheHud220Threshold(float hunger, bool expected)
    {
        Assert.Equal(expected, VampireFeedPolicy.ShouldSeekAutomaticFeed(hunger));
    }

    [Fact]
    public void AutomaticFeedingPrefersTheHighestBloodPoolEvenWhenFartherAway()
    {
        Assert.True(VampireFeedPolicy.IsBetterAutomaticTarget(
            candidateBloodPool: 400.0,
            candidateDistanceSquared: 900f,
            candidateSlot: 7,
            bestBloodPool: 200.0,
            bestDistanceSquared: 4f,
            bestSlot: 1));
        Assert.False(VampireFeedPolicy.IsBetterAutomaticTarget(
            candidateBloodPool: 100.0,
            candidateDistanceSquared: 1f,
            candidateSlot: 1,
            bestBloodPool: 200.0,
            bestDistanceSquared: 900f,
            bestSlot: 7));
    }

    [Fact]
    public void AutomaticFeedingBreaksBloodPoolTiesByDistanceThenSlot()
    {
        Assert.True(VampireFeedPolicy.IsBetterAutomaticTarget(
            200.0, 4f, 8, 200.0, 9f, 2));
        Assert.False(VampireFeedPolicy.IsBetterAutomaticTarget(
            200.0, 9f, 1, 200.0, 4f, 8));
        Assert.True(VampireFeedPolicy.IsBetterAutomaticTarget(
            200.0, 4f, 2, 200.0, 4f, 8));
        Assert.False(VampireFeedPolicy.IsBetterAutomaticTarget(
            200.0, 4f, 8, 200.0, 4f, 2));
    }

    [Theory]
    [InlineData(2.499f, false, false, true)]
    [InlineData(2.5f, false, false, false)]
    [InlineData(3f, true, false, true)]
    [InlineData(3f, false, true, true)]
    [InlineData(3f, true, true, true)]
    [InlineData(float.NaN, false, false, false)]
    public void PermanentFeedRunsWhileAnyBodyPartOrBloodIsNotFullOrHungerBelow250(
        float hunger,
        bool anyBodyPartBelowFull,
        bool bloodBelowFull,
        bool expected)
    {
        Assert.Equal(
            expected,
            VampireFeedPolicy.ShouldRunPermanentFeed(hunger, anyBodyPartBelowFull, bloodBelowFull));
    }

    private static bool Eligible(
        bool isDead,
        bool organic = true,
        bool animal = false,
        bool unconscious = false,
        bool bloodRemaining = true,
        bool canPickUp = false,
        bool friendlyOrPlayer = false,
        bool inPlayerOwnedCage = false)
    {
        return VampireFeedPolicy.IsEligibleTarget(
            organic,
            isDead,
            animal,
            unconscious,
            bloodRemaining,
            canPickUp,
            friendlyOrPlayer,
            inPlayerOwnedCage);
    }
}
