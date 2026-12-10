using System.Collections.Generic;
using System.Reflection;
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
            // Frame defs copy artificialForMeditationPurposes from the building they become, but have
            // no cost of their own. Judge them as that building, made from the frame's stuff.
            var def = building is Frame { def.entityDefToBuild: ThingDef built } ? built : building.def;
            if (def.building == null)
                return false;

            return GetNaturalType(def) switch
            {
                NaturalType.Always => true,
                NaturalType.DependsOnStuff => building.Stuff?.IsNaturalMaterial() == true,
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

    // While a building is being placed, Designator_Place.DrawBeforeGhost (and Designator_Install.DrawGhost)
    // draw red lines from the ghost to every meditation focus and Gauranlen tree it would affect. Both
    // checks only get the def, so the ThingDef overload above can't tell a wooden wall from a steel one.
    // Use the stuff picked in the placing designator instead. These two methods only check for artificial
    // buildings, so turning their result to false doesn't hide any other effect.
    [HarmonyPatch]
    private static class PatchWillBeAffectedBy
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.DeclaredMethod(typeof(CompMeditationFocus), nameof(CompMeditationFocus.WillBeAffectedBy));
            yield return AccessTools.DeclaredMethod(typeof(CompTreeConnection), nameof(CompTreeConnection.WillBeAffectedBy));
        }

        private static void Postfix(ThingDef def, ref bool __result)
        {
            if (__result && def?.building != null && GetNaturalType(def) == NaturalType.DependsOnStuff && PlacingStuff(def)?.IsNaturalMaterial() == true)
                __result = false;
        }

        private static ThingDef PlacingStuff(ThingDef def)
        {
            if (Find.CurrentMap == null || Find.DesignatorManager.SelectedDesignator is not Designator_Place place || place.PlacingDef != def)
                return null;
            // Designator_Install.StuffDef is always null, the stuff is on the building being installed.
            return place is Designator_Install install ? install.ThingToInstall?.Stuff : place.StuffDef;
        }
    }

    // Changing the difficulty during a game can switch buildings to their other cost list, and with it
    // their classification. Vanilla only clears the artificial building caches when one spawns or
    // despawns, so clear them here, right after vanilla rechecks which cost lists apply.
    [HarmonyPatch(typeof(Page_SelectStorytellerInGame), nameof(Page_SelectStorytellerInGame.PreClose))]
    private static class PatchSelectStorytellerInGameClose
    {
        private static void Postfix()
        {
            var maps = Find.Maps;
            for (var i = 0; i < maps.Count; i++)
                maps[i].listerArtificialBuildingsForMeditation.artificialBuildingsPerCell.Clear();
        }
    }
}
