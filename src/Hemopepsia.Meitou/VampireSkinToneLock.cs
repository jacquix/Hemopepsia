using System.Numerics;
using HarmonyLib;
using Meitou.Data;
using Meitou.Data.Characters;
using Meitou.Data.Fcs;
using Meitou.Game.Editor;

namespace Hemopepsia.Meitou;

/// <summary>Keeps every vampire look on the brightest available skin-tone colour.</summary>
internal static class VampireSkinToneLock
{
    public static void EnforceSession(CharacterEditorPanel panel)
    {
        var session = panel.Editor;
        if (session is null)
        {
            return;
        }

        foreach (CharacterDraft draft in session.Drafts.Values)
        {
            EnforceDraft(draft);
        }
    }

    public static void EnforceDraft(CharacterDraft? draft)
    {
        if (draft is null || !VampireRaceCatalog.IsVampire(draft.Race))
        {
            return;
        }

        EditorControl? skin = FindSkinTone(draft.Controls(EditorTab.Body));
        if (skin is null)
        {
            return;
        }

        if (skin.Colour is null)
        {
            return;
        }

        int brightest = BrightestValue(skin.Colour);
        if (draft.Value(skin) != brightest)
        {
            draft.Set(skin, brightest);
        }
    }

    public static void EnforceSanitized(
        GameDatabase db,
        string installRoot,
        GameRecord race,
        FcsRecord result)
    {
        if (!VampireRaceCatalog.IsVampire(race))
        {
            return;
        }

        bool female = result.Bools.TryGetValue("sex female", out bool femaleFlag)
            && femaleFlag
            && !race.GetBool("single gender", false);
        AppearanceLimits? limits = CharacterDraft.ReadLimits(db, installRoot, race, female);
        AppearanceColourRange? skin = limits?.Colours.FirstOrDefault(
            colour => colour.Name == "Skin Tone" && colour.Category == AppearanceCategory.Body);
        if (skin is null)
        {
            return;
        }

        result.Vector3S["Skin Tone"] = skin.ColourAt(BrightestValue(skin));
    }

    internal static int BrightestValue(EditorControl control) =>
        control.Colour is { } range ? BrightestValue(range) : control.Mid;

    internal static int BrightestValue(AppearanceColourRange range)
    {
        int bestValue = range.Min;
        double bestBrightness = double.NegativeInfinity;
        for (int value = range.Min; value <= range.Max; value++)
        {
            double brightness = Brightness(range.ColourAt(value));
            if (brightness > bestBrightness)
            {
                bestBrightness = brightness;
                bestValue = value;
            }
        }

        return bestValue;
    }

    private static EditorControl? FindSkinTone(IReadOnlyList<EditorControl> controls)
    {
        foreach (EditorControl control in controls)
        {
            if (control.Kind == EditorControlKind.Colour && control.Label == "Skin Tone")
            {
                return control;
            }
        }

        return null;
    }

    private static double Brightness(Vector3 colour) =>
        (0.2126 * colour.X) + (0.7152 * colour.Y) + (0.0722 * colour.Z);
}

[HarmonyPatch(typeof(CharacterDraft), nameof(CharacterDraft.Set))]
internal static class CharacterDraftSkinToneSetPatch
{
    [HarmonyPrefix]
    public static void Prefix(CharacterDraft __instance, EditorControl c, ref int value)
    {
        if (c.Kind == EditorControlKind.Colour
            && c.Label == "Skin Tone"
            && VampireRaceCatalog.IsVampire(__instance.Race))
        {
            value = VampireSkinToneLock.BrightestValue(c);
        }
    }
}

[HarmonyPatch(typeof(CharacterDraft), nameof(CharacterDraft.Randomise))]
internal static class CharacterDraftRandomiseVampireTonePatch
{
    [HarmonyPostfix]
    public static void Postfix(CharacterDraft __instance)
    {
        VampireSkinToneLock.EnforceDraft(__instance);
    }
}

[HarmonyPatch(typeof(CharacterDraft), nameof(CharacterDraft.Reset))]
internal static class CharacterDraftResetVampireTonePatch
{
    [HarmonyPostfix]
    public static void Postfix(CharacterDraft __instance)
    {
        VampireSkinToneLock.EnforceDraft(__instance);
    }
}

[HarmonyPatch(typeof(CharacterDraft), nameof(CharacterDraft.SetRace))]
internal static class CharacterDraftSetRaceVampireTonePatch
{
    [HarmonyPostfix]
    public static void Postfix(CharacterDraft __instance)
    {
        VampireSkinToneLock.EnforceDraft(__instance);
    }
}

[HarmonyPatch(typeof(CharacterDraft), nameof(CharacterDraft.SetFemale))]
internal static class CharacterDraftSetFemaleVampireTonePatch
{
    [HarmonyPostfix]
    public static void Postfix(CharacterDraft __instance)
    {
        VampireSkinToneLock.EnforceDraft(__instance);
    }
}

[HarmonyPatch(typeof(CharacterDraft), nameof(CharacterDraft.Import))]
internal static class CharacterDraftImportVampireTonePatch
{
    [HarmonyPostfix]
    public static void Postfix(CharacterDraft __instance)
    {
        VampireSkinToneLock.EnforceDraft(__instance);
    }
}

[HarmonyPatch(typeof(CharacterDraft), nameof(CharacterDraft.Sanitize))]
internal static class CharacterDraftSanitizeVampireTonePatch
{
    [HarmonyPostfix]
    public static void Postfix(
        GameDatabase db,
        string installRoot,
        GameRecord race,
        ref FcsRecord __result)
    {
        VampireSkinToneLock.EnforceSanitized(db, installRoot, race, __result);
    }
}
