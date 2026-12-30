using System;
using HarmonyLib;
using Hemopepsia.Core;
using Meitou.Simulation;
using Meitou.Simulation.Bodies;
using Meitou.Simulation.Factions;

namespace Hemopepsia.Meitou;

/// <summary>
/// Presents a validated lethal Feed as a fatal vampire bite while keeping the
/// native DeathCause.BloodLoss expected by the rest of the game.
/// </summary>
[HarmonyPatch(typeof(SquadManagement), "DeathMessage")]
internal static class VampireFatalBiteMessagePatch
{
    [HarmonyPrefix]
    public static bool Prefix(CharacterCold? cold, string name, ref string __result)
    {
        if (cold is null
            || HemopepsiaRuntime.Feed is not { } feed
            || !feed.IsFatalBiteVictim(cold.Id))
        {
            return true;
        }

        __result = VampireFeedPolicy.FatalVampireBiteDeathMessage(name);
        return false;
    }
}

/// <summary>Labels our drain kill in the game's own death line in log.txt.</summary>
[HarmonyPatch(typeof(DownLog), "Text")]
internal static class VampireFatalBiteLogPatch
{
    [HarmonyPostfix]
    public static void Postfix(
        World __0,
        int __1,
        object __2,
        MedicalState? __3,
        ref string __result)
    {
        if (__3 is null
            || __3.Cause != DeathCause.BloodLoss
            || __2.ToString() != "Dead"
            || HemopepsiaRuntime.Feed?.IsFatalBiteVictim(__0.Characters.IdOf(__1)) != true)
        {
            return;
        }

        const string native = "died: " + nameof(DeathCause.BloodLoss);
        if (__result.IndexOf(native, StringComparison.Ordinal) >= 0)
        {
            __result = __result.Replace(
                native,
                "died: " + VampireFeedPolicy.FatalVampireBiteLabel,
                StringComparison.Ordinal);
        }
    }
}
