using Hemopepsia.Core;
using Xunit;

namespace Hemopepsia.Tests;

public sealed class VampireRaceIdentityTests
{
    [Fact]
    public void CloneIdsAreStableOwnedAndNotDoublePrefixed()
    {
        string clone = VampireRaceIdentity.CloneId("17-gamedata.quack");

        Assert.Equal("hemopepsia.vampire.17-gamedata.quack", clone);
        Assert.Equal(clone, VampireRaceIdentity.CloneId(clone));
        Assert.True(VampireRaceIdentity.IsVampireRaceId(clone));
        Assert.False(VampireRaceIdentity.IsVampireRaceId("17-gamedata.quack"));
        Assert.False(VampireRaceIdentity.IsVampireRaceId(null));
    }

    [Fact]
    public void CloneNameAddsTheSuffixOnce()
    {
        Assert.Equal("Greenlander Vampire", VampireRaceIdentity.CloneName("Greenlander"));
        Assert.Equal("Shek Vampire", VampireRaceIdentity.CloneName("Shek Vampire"));
        Assert.Equal("Vampire", VampireRaceIdentity.CloneName(" "));
    }
}
