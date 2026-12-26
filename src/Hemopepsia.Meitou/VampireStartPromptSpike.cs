using System.Reflection;
using HarmonyLib;
using Meitou.Data;
using Meitou.Data.Characters;
using Meitou.Game;
using Meitou.Game.Editor;
using Meitou.Game.Title;
using Meitou.Game.Ui;

namespace Hemopepsia.Meitou;

/// <summary>
/// Spike 3: use the game's shared confirmation modal from the common title
/// action. A later production step replaces this probe-only flag with the real
/// creation allowlist and race filtering.
/// </summary>
internal static class VampireStartPrompt
{
    private static readonly FieldInfo PlayerField =
        AccessTools.Field(typeof(FrontendScreens), "<player>P")
        ?? throw new MissingFieldException(typeof(FrontendScreens).FullName, "<player>P");

    public static bool TitleActionPrefix(FrontendScreens __instance, MyGuiEvent e)
    {
        if (e is null || e.Screen != "title" || e.Widget != "NewGameButton")
        {
            return true;
        }

        var player = (PlayerInterface?)PlayerField.GetValue(__instance);
        if (player is null)
        {
            return true;
        }

        const string title = "HEMOPEPSIA";
        const string question = "Start as a vampire?";
        SpikeRuntime.PromptPending = false;
        Interlocked.Increment(ref SpikeRuntime.PromptShownCount);
        player.Confirm(
            title,
            question,
            () =>
            {
                SpikeRuntime.PromptPending = true;
                Interlocked.Increment(ref SpikeRuntime.PromptYesCount);
                player.AdvancedOptions.AdvancedOpen = false;
                player.FaithfulScreens.Open("new-game");
            },
            yes: "YES",
            cancel: "NO");
        return false;
    }

    public static void ObserveEditorRaces(IReadOnlyList<EditorRaceGroup>? races)
    {
        if (races is null)
        {
            return;
        }

        Interlocked.Increment(ref SpikeRuntime.EditorRaceCalls);
        bool sawClone = false;
        var names = new List<string>();
        foreach (EditorRaceGroup group in races)
        {
            foreach (GameRecord race in group.Races)
            {
                names.Add($"{race.BaseName}[{race.StringId}]");
                if (string.Equals(race.StringId, VampireRaceSpike.CloneId, StringComparison.OrdinalIgnoreCase))
                {
                    sawClone = true;
                }
            }
        }

        SpikeRuntime.LastEditorRaces = string.Join(", ", names);
        SpikeRuntime.EditorSawClone |= sawClone;
        SpikeRuntime.EditorSawPromptPending |= SpikeRuntime.PromptPending;
    }
}

[HarmonyPatch(typeof(FrontendScreens), "TitleAction")]
internal static class TitleActionVampirePromptPatch
{
    [HarmonyPrefix]
    public static bool Prefix(FrontendScreens __instance, MyGuiEvent e)
    {
        return VampireStartPrompt.TitleActionPrefix(__instance, e);
    }
}

[HarmonyPatch(typeof(CharacterEditorPanel), "EditorRaces")]
internal static class EditorRacesObservationPatch
{
    [HarmonyPostfix]
    public static void Postfix(IReadOnlyList<EditorRaceGroup> __result)
    {
        VampireStartPrompt.ObserveEditorRaces(__result);
    }
}
