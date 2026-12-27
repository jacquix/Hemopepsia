using HarmonyLib;
using Meitou.Simulation;
using Meitou.Simulation.Player;

namespace Hemopepsia.Meitou;

/// <summary>Grants the Hemopepsia note once when a requested vampire start is confirmed.</summary>
[HarmonyPatch(typeof(PlayerSystem), "FinishInitialCreation")]
internal static class VampireCreationNotePatch
{
    [HarmonyPrefix]
    public static void Prefix(PlayerFaction faction, out CharacterId[]? __state)
    {
        __state = faction.InitialCreationMembers;
    }

    [HarmonyPostfix]
    public static void Postfix(World world, CharacterId[]? __state)
    {
        if (VampireCreation.Pending && __state is not null)
        {
            HemopepsiaNote.Grant(world, __state);
        }
    }
}
