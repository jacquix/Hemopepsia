using HarmonyLib;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;

namespace Hemopepsia.Meitou;

[HarmonyPatch(typeof(DeathObservers), "Report")]
internal static class VampireFeedKillCreditPatch
{
    [HarmonyPrefix]
    public static void Prefix(World world, int slot, ref CharacterId killer)
    {
        world.SystemOf<VampireFeedSystem>()?.ClaimDrainKillCredit(world, slot, ref killer);
    }
}
