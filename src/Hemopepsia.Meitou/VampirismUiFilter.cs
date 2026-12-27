using HarmonyLib;
using Meitou.Game.Ui;
using Meitou.Game.Ui.Hud;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;

namespace Hemopepsia.Meitou;

/// <summary>Supplies the character being shown while the two stats windows list mod skills.</summary>
internal static class VampirismUiContext
{
    [ThreadStatic] private static CharacterSnapshot? _lead;
    [ThreadStatic] private static int _depth;

    public static void Enter(CharacterSnapshot? lead)
    {
        if (_depth++ == 0)
        {
            _lead = lead;
        }
    }

    public static void Exit()
    {
        if (_depth == 0)
        {
            return;
        }

        if (--_depth == 0)
        {
            _lead = null;
        }
    }

    public static bool HideVampirismGroupForCurrentCharacter()
    {
        if (_depth == 0)
        {
            return false;
        }

        return _lead is null || !VampireUiExtension.IsVampire(_lead);
    }
}

[HarmonyPatch(typeof(StatsWindow.StatColumn), "Add")]
internal static class FaithfulStatsVampirismFilterPatch
{
    [HarmonyPrefix]
    public static void Prefix(CharacterSnapshot? lead)
    {
        VampirismUiContext.Enter(lead);
    }

    [HarmonyPostfix]
    public static void Postfix()
    {
        VampirismUiContext.Exit();
    }
}

[HarmonyPatch(typeof(MeitouStatsWindow), "DrawSkillColumn")]
internal static class MeitouStatsVampirismFilterPatch
{
    [HarmonyPrefix]
    public static void Prefix(CharacterSnapshot? lead)
    {
        VampirismUiContext.Enter(lead);
    }

    [HarmonyPostfix]
    public static void Postfix()
    {
        VampirismUiContext.Exit();
    }
}

[HarmonyPatch(typeof(ModSkills), nameof(ModSkills.Listed))]
internal static class VampirismListedFilterPatch
{
    [HarmonyPostfix]
    public static void Postfix(ref IReadOnlyList<(int Index, string? Heading)> __result)
    {
        if (!VampirismUiContext.HideVampirismGroupForCurrentCharacter())
        {
            return;
        }

        var filtered = new List<(int Index, string? Heading)>(__result.Count);
        foreach ((int index, string? heading) in __result)
        {
            if (ModSkills.All[index].Group == VampirismSystem.GroupName)
            {
                continue;
            }

            filtered.Add((index, heading));
        }

        __result = filtered;
    }
}
