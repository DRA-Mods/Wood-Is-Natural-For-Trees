using HarmonyLib;
using RimWorld;
using Verse;

namespace WoodIsNaturalForTrees;

internal static class HarmonyPatches
{
    // Picks the classification for the cost list that applies at the current difficulty,
    // the same way BuildableDef.CostList does. CostListForDifficulty.Applies caches its
    // result per Difficulty instance, so this stays cheap.
    private static NaturalType GetNaturalType(ThingDef def)
    {
        var forDifficulty = def.costListForDifficulty;
        if (forDifficulty is { Applies: true })
            return forDifficulty.IsNatural();
        return def.building.IsNatural();
    }

    [HarmonyPatch(typeof(MeditationUtility), nameof(MeditationUtility.CountsAsArtificialBuilding), typeof(Thing))]
    private static class PatchCountsAsArtificialBuildingThing
    {
        private static void Postfix(Thing t, ref bool __result)
        {
            if (__result && t is Building building && IsNatural(building))
                __result = false;
        }

        // Not cached on the building itself. Its constructor runs before ThingMaker or
        // ExposeData set its Stuff, and Stuff can be changed later without a hookable
        // call. Both values read here are cached on the defs, so this stays cheap.
        private static bool IsNatural(Building building)
        {
            if (building.def.building == null)
                return false;

            return GetNaturalType(building.def) switch
            {
                NaturalType.Always => true,
                NaturalType.DependsOnStuff => building.Stuff?.stuffProps?.IsNatural() == true,
                _ => false
            };
        }
    }

    [HarmonyPatch(typeof(MeditationUtility), nameof(MeditationUtility.CountsAsArtificialBuilding), typeof(ThingDef), typeof(Faction))]
    private static class PatchCountsAsArtificialBuildingDef
    {
        private static void Postfix(ThingDef def, ref bool __result)
        {
            if (__result && def?.building != null && GetNaturalType(def) == NaturalType.Always)
                __result = false;
        }
    }
}
