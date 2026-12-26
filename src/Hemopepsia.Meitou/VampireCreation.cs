using System.Reflection;
using HarmonyLib;
using Meitou.Data;
using Meitou.Data.Characters;
using Meitou.Game;
using Meitou.Game.Editor;
using Meitou.Game.Title;
using Meitou.Game.Ui;
using Meitou.Simulation;
using Meitou.Simulation.Editing;
using Meitou.Simulation.Player;

namespace Hemopepsia.Meitou;

/// <summary>Tracks the explicit vampire start and its creation-only race allowlist.</summary>
internal static class VampireCreation
{
    private static int _pending;
    private static int _active;

    public static bool Pending => Volatile.Read(ref _pending) != 0;
    public static bool Active => Volatile.Read(ref _active) != 0;

    public static void BeginPrompt()
    {
        Volatile.Write(ref _pending, 0);
        Volatile.Write(ref _active, 0);
    }

    public static void AcceptPrompt()
    {
        Volatile.Write(ref _pending, 1);
    }

    public static void OnWorldReady(World world, bool fromSave, GameDatabase data)
    {
        if (fromSave)
        {
            Volatile.Write(ref _pending, 0);
            Volatile.Write(ref _active, 0);
            return;
        }

        ApplyToCreation(world, data);
    }

    public static void Tick(World world, GameDatabase data)
    {
        ApplyToCreation(world, data);
    }

    private static void ApplyToCreation(World world, GameDatabase data)
    {
        if (!Pending)
        {
            Volatile.Write(ref _active, 0);
            return;
        }

        IReadOnlyList<PlayerFaction> factions = world.Players.Factions;
        bool inCreation = false;
        foreach (PlayerFaction faction in factions)
        {
            if (faction.InCreation)
            {
                inCreation = true;
                break;
            }
        }

        if (!inCreation)
        {
            bool wasActive = Active;
            Volatile.Write(ref _active, 0);
            if (wasActive)
            {
                Volatile.Write(ref _pending, 0);
            }
            return;
        }

        IReadOnlyList<string> cloneIds = VampireRaceCatalog.CloneIds(data);
        if (cloneIds.Count == 0)
        {
            Volatile.Write(ref _active, 0);
            return;
        }

        foreach (PlayerFaction faction in factions)
        {
            if (faction.InCreation
                && (faction.CreationRaces is null || !faction.CreationRaces.SequenceEqual(cloneIds)))
            {
                faction.CreationRaces = cloneIds;
            }
        }

        Volatile.Write(ref _active, 1);
    }
}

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

        VampireCreation.BeginPrompt();
        player.Confirm(
            "HEMOPEPSIA",
            "Start as a vampire?",
            () =>
            {
                VampireCreation.AcceptPrompt();
                player.AdvancedOptions.AdvancedOpen = false;
                player.FaithfulScreens.Open("new-game");
            },
            yes: "YES",
            cancel: "NO");
        return false;
    }

    internal static IReadOnlyList<EditorRaceGroup> OnlyVampires(IReadOnlyList<EditorRaceGroup> races)
    {
        var filtered = new List<EditorRaceGroup>(races.Count);
        foreach (EditorRaceGroup group in races)
        {
            var cloneRaces = new List<GameRecord>();
            foreach (GameRecord race in group.Races)
            {
                if (VampireRaceCatalog.IsVampire(race))
                {
                    cloneRaces.Add(race);
                }
            }

            if (cloneRaces.Count > 0)
            {
                filtered.Add(new EditorRaceGroup(group.Group, cloneRaces));
            }
        }

        return filtered;
    }

    internal static IReadOnlyList<EditorRaceGroup> WithoutVampires(IReadOnlyList<EditorRaceGroup> races)
    {
        var filtered = new List<EditorRaceGroup>(races.Count);
        foreach (EditorRaceGroup group in races)
        {
            var normalRaces = new List<GameRecord>();
            foreach (GameRecord race in group.Races)
            {
                if (!VampireRaceCatalog.IsVampire(race))
                {
                    normalRaces.Add(race);
                }
            }

            if (normalRaces.Count > 0)
            {
                filtered.Add(new EditorRaceGroup(group.Group, normalRaces));
            }
        }

        return filtered;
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

[HarmonyPatch(typeof(PlayableRaces), nameof(PlayableRaces.Of), [typeof(GameDatabase)])]
internal static class PlayableRacesVampireVisibilityPatch
{
    [HarmonyPostfix]
    public static void Postfix(ref IReadOnlyList<EditorRaceGroup> __result)
    {
        if (!VampireCreation.Active)
        {
            __result = VampireStartPrompt.WithoutVampires(__result);
        }
    }
}

[HarmonyPatch(typeof(CharacterEditorPanel), nameof(CharacterEditorPanel.EditorRaces))]
internal static class EditorRacesVampireCreationPatch
{
    [HarmonyPostfix]
    public static void Postfix(
        CharacterEditorPanel __instance,
        ref IReadOnlyList<EditorRaceGroup> __result)
    {
        if (VampireCreation.Active && __instance.Editor?.Kind == EditKind.Creation)
        {
            __result = VampireStartPrompt.OnlyVampires(__result);
        }

        VampireSkinToneLock.EnforceSession(__instance);
    }
}
