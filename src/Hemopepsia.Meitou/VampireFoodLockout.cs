using HarmonyLib;
using Meitou.Data.Gameplay.Bodies;
using Meitou.Simulation;
using Meitou.Simulation.Items;

namespace Hemopepsia.Meitou;

/// <summary>Vampire races get no hunger from food, including direct eating paths.</summary>
[HarmonyPatch(typeof(FeedSystem), "CanEat")]
internal static class VampireCanEatPatch
{
    [HarmonyPrefix]
    public static bool Prefix(RaceData race, ref bool __result)
    {
        if (!VampireRaceCatalog.IsVampire(race))
        {
            return true;
        }

        __result = false;
        return false;
    }
}

[HarmonyPatch(typeof(FeedSystem), "Eat")]
internal static class VampireEatPatch
{
    [HarmonyPrefix]
    public static bool Prefix(World world, int slot)
    {
        return !VampireRaceCatalog.IsVampire(world.Characters.Cold(slot)?.Race);
    }
}

[HarmonyPatch(typeof(FeedSystem), "EatsLimbs")]
internal static class VampireEatsLimbsPatch
{
    [HarmonyPrefix]
    public static bool Prefix(CharacterCold cold, ref bool __result)
    {
        if (!VampireRaceCatalog.IsVampire(cold.Race))
        {
            return true;
        }

        __result = false;
        return false;
    }
}
