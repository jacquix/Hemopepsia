namespace Hemopepsia.Core;

/// <summary>One eyeball-atlas circle in normalized head-texture coordinates.</summary>
public readonly record struct VampireEyeTint(float CentreX, float CentreY, float Radius);

/// <summary>Pure lookup rules for red-eye tints on cloned vampire races.</summary>
public static class VampireEyeTintRules
{
    // Eye-atlas positions are normalized to the full head texture (x right,
    // y down). The four human-male heads share one atlas, as do the four
    // human-female heads; Shek and Hive atlases use their own positions.
    private static readonly Dictionary<string, VampireEyeTint> ByTexture =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["human_male_head_diffuse_HI.dds"] = new(0.111f, 0.740f, 0.030f),
            ["human_male_head_variant2_diffuse_HI.dds"] = new(0.111f, 0.740f, 0.030f),
            ["human_male_head_variant3_diffuse_HI.dds"] = new(0.111f, 0.740f, 0.030f),
            ["human_male_head_variant5_diffuse_HI.dds"] = new(0.111f, 0.740f, 0.030f),
            ["human_male_head_variant6_diffuse_HI.dds"] = new(0.111f, 0.740f, 0.030f),
            ["human_female_head_diffuse_HI.dds"] = new(0.164f, 0.840f, 0.030f),
            ["human_female_head_variant2_diffuse_HI.dds"] = new(0.164f, 0.840f, 0.030f),
            ["human_female_head_variant3_diffuse_HI.dds"] = new(0.164f, 0.840f, 0.030f),
            ["human_female_head_variant5_diffuse_HI.dds"] = new(0.164f, 0.840f, 0.030f),
            ["human_female_head_variant6_diffuse_HI.dds"] = new(0.164f, 0.840f, 0.030f),
            ["bone_female_head_diffuse_HI.dds"] = new(0.092f, 0.771f, 0.032f),
            ["bone_female_head_diffuse_variant2_HI.dds"] = new(0.092f, 0.771f, 0.032f),
            ["bone_female_head_diffuse_variant3_HI.dds"] = new(0.092f, 0.771f, 0.032f),
            ["bone_male_head_diffuse_HI.dds"] = new(0.076f, 0.910f, 0.036f),
            ["bone_male_head_diffuse_variant2_HI.dds"] = new(0.076f, 0.910f, 0.036f),
            ["bone_male_head_diffuse_variant3_HI.dds"] = new(0.076f, 0.910f, 0.036f),
            ["stick_people_head1_diffuse.dds"] = new(0.1385f, 0.1535f, 0.145f),
            ["stick_people_head2_diffuse.dds"] = new(0.1705f, 0.160f, 0.150f),
            ["stick_people_head3_diffuse.dds"] = new(0.1385f, 0.1535f, 0.145f),
        };

    public static bool TryGet(string? raceId, string? texturePath, out VampireEyeTint tint)
    {
        tint = default;
        if (!VampireRaceIdentity.IsVampireRaceId(raceId)
            || string.IsNullOrWhiteSpace(texturePath))
        {
            return false;
        }

        string normalized = texturePath.Replace('\\', '/');
        int slash = normalized.LastIndexOf('/');
        string name = slash >= 0 ? normalized[(slash + 1)..] : normalized;
        return ByTexture.TryGetValue(name, out tint);
    }
}
