using HarmonyLib;
using Meitou.Game.Ui;
using Meitou.Game.Ui.Hud;
using Meitou.Simulation;

namespace Hemopepsia.Meitou;

/// <summary>Refreshes the faithful stats window's Vampirism description before it is built.</summary>
[HarmonyPatch(typeof(StatsWindow), "AddModSkillDescription")]
internal static class FaithfulStatsVampirismProfilePatch
{
    [HarmonyPrefix]
    public static void Prefix(CharacterSnapshot? lead)
    {
        VampirismSystem.RefreshProfileAffects(lead);
    }
}

/// <summary>Refreshes the Meitou stats window's Vampirism detail before it resolves its values.</summary>
[HarmonyPatch(typeof(MeitouStatsWindow), "TryResolveSelectedStat")]
internal static class MeitouStatsVampirismProfilePatch
{
    [HarmonyPrefix]
    public static void Prefix(CharacterSnapshot? lead)
    {
        VampirismSystem.RefreshProfileAffects(lead);
    }
}
