using Hemopepsia.Core;
using Xunit;

namespace Hemopepsia.Tests;

public sealed class VampireEyeTintRulesTests
{
    [Theory]
    [InlineData("human_male_head_diffuse_HI.dds", 0.111f, 0.740f, 0.030f)]
    [InlineData("human_female_head_diffuse_HI.dds", 0.164f, 0.840f, 0.030f)]
    [InlineData("bone_male_head_diffuse_HI.dds", 0.076f, 0.910f, 0.036f)]
    [InlineData("bone_female_head_diffuse_HI.dds", 0.092f, 0.771f, 0.032f)]
    [InlineData("stick_people_head1_diffuse.dds", 0.1385f, 0.1535f, 0.145f)]
    [InlineData("stick_people_head2_diffuse.dds", 0.1705f, 0.160f, 0.150f)]
    [InlineData("stick_people_head3_diffuse.dds", 0.1385f, 0.1535f, 0.145f)]
    public void KnownAtlasGivesCalibratedEyeCircle(string texture, float x, float y, float radius)
    {
        string race = VampireRaceIdentity.CloneId("race-under-test");
        string path = @".\data\character\skins\somewhere\" + texture;

        Assert.True(VampireEyeTintRules.TryGet(race, path, out VampireEyeTint tint));
        Assert.Equal(x, tint.CentreX);
        Assert.Equal(y, tint.CentreY);
        Assert.Equal(radius, tint.Radius);
    }

    [Fact]
    public void EveryKnownHeadVariantResolvesCaseInsensitivelyForVampires()
    {
        string race = VampireRaceIdentity.CloneId("race-under-test");
        string[] textures =
        [
            "human_male_head_diffuse_HI.dds",
            "human_male_head_variant2_diffuse_HI.dds",
            "human_male_head_variant3_diffuse_HI.dds",
            "human_male_head_variant5_diffuse_HI.dds",
            "human_male_head_variant6_diffuse_HI.dds",
            "human_female_head_diffuse_HI.dds",
            "human_female_head_variant2_diffuse_HI.dds",
            "human_female_head_variant3_diffuse_HI.dds",
            "human_female_head_variant5_diffuse_HI.dds",
            "human_female_head_variant6_diffuse_HI.dds",
            "bone_male_head_diffuse_HI.dds",
            "bone_male_head_diffuse_variant2_HI.dds",
            "bone_male_head_diffuse_variant3_HI.dds",
            "bone_female_head_diffuse_HI.dds",
            "bone_female_head_diffuse_variant2_HI.dds",
            "bone_female_head_diffuse_variant3_HI.dds",
            "stick_people_head1_diffuse.dds",
            "stick_people_head2_diffuse.dds",
            "stick_people_head3_diffuse.dds",
        ];

        foreach (string texture in textures)
        {
            Assert.True(VampireEyeTintRules.TryGet(race, "C:/foreign/root/" + texture.ToUpperInvariant(), out _));
        }
    }

    [Fact]
    public void NonVampiresAndUnknownTexturesGetNoTint()
    {
        string vampire = VampireRaceIdentity.CloneId("race-under-test");
        const string human = "human_male_head_diffuse_HI.dds";

        Assert.False(VampireEyeTintRules.TryGet("race-under-test", human, out _));
        Assert.False(VampireEyeTintRules.TryGet(vampire, "unknown_head_diffuse.dds", out _));
        Assert.False(VampireEyeTintRules.TryGet(vampire, "", out _));
        Assert.False(VampireEyeTintRules.TryGet(null, human, out _));
    }
}
