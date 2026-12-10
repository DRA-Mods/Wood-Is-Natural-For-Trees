using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace WoodIsNaturalForTrees;

public class WoodIsNaturalForTreesMod : Mod
{
    public static WoodIsNaturalForTreesSettings Settings { get; private set; }

    public WoodIsNaturalForTreesMod(ModContentPack content) : base(content)
    {
        LongEventHandler.ExecuteWhenFinished(() =>
        {
            Settings = GetSettings<WoodIsNaturalForTreesSettings>();
            RegenerateDefData();
        });

        new Harmony("Dra.WoodIsNaturalForTrees").PatchAll(Assembly.GetExecutingAssembly());
    }

    public override void DoSettingsWindowContents(Rect inRect) => Settings.DoSettingsWindowContents(inRect);

    public override string SettingsCategory() => "Wood Is Natural (For Trees)";

    public override void WriteSettings()
    {
        base.WriteSettings();
        Settings.ApplyChangesIfNeeded();
    }

    // Vanilla only clears the per-map caches of artificial buildings when one spawns or despawns,
    // so they have to be cleared whenever the classification changes during a game.
    // Everything else in vanilla that depends on it either asks these caches or rechecks on its own shortly.
    internal static void ClearArtificialBuildingCaches()
    {
        if (Current.Game == null)
            return;

        var maps = Find.Maps;
        for (var i = 0; i < maps.Count; i++)
            maps[i].listerArtificialBuildingsForMeditation.artificialBuildingsPerCell.Clear();
    }

    internal static void RegenerateDefData()
    {
        // Cache whether each material (any item, stuff or not) is natural first,
        // as the building pass below and the per-building checks during the game both read it.
        Parallel.ForEach(DefDatabase<ThingDef>.AllDefsListForReading, x =>
        {
            x?.IsNaturalMaterial() = x.CalculateIsNaturalMaterial();
        });

        // Stuff that is natural, by category or by override. A building only depends on
        // its stuff if it can be made from at least one of these.
        var naturalStuff = DefDatabase<ThingDef>.AllDefsListForReading.FindAll(x => x is { IsStuff: true } && x.IsNaturalMaterial());

        // Cache if a building is natural, not, or depends on stuff.
        // Needs a second pass, since this data depends on the data set in first pass.
        Parallel.ForEach(DefDatabase<ThingDef>.AllDefsListForReading, x =>
        {
            if (x is not { IsClassifiedBuilding: true })
                return;

            // Read the fields directly instead of the CostList/CostStuffCount properties.
            // Those pick a variant based on the current difficulty, while both variants
            // need classifying here so the game can switch between them at any time.
            x.building.IsNatural() = Classify(x, x.costList, x.costStuffCount, naturalStuff);

            if (x.costListForDifficulty is { } forDifficulty)
                forDifficulty.IsNatural() = Classify(x, forDifficulty.costList, forDifficulty.costStuffCount, naturalStuff);
        });

        ClearArtificialBuildingCaches();
    }

    private static NaturalType Classify(ThingDef def, List<ThingDefCountClass> costList, int costStuffCount, List<ThingDef> naturalStuff)
    {
        // Get the base cost (depending on if stuffable or not)
        var stuffCost = def.MadeFromStuff ? costStuffCount : 0;
        var cost = stuffCost;
        // Get the total cost of allowed materials
        var allowedCost = 0;

        if (costList != null)
        {
            for (var i = 0; i < costList.Count; i++)
            {
                var thingCost = costList[i];
                cost += thingCost.count;
                if (thingCost.thingDef?.IsNaturalMaterial() == true)
                    allowedCost += thingCost.count;
            }
        }

        // Buildings without any cost (ruins, map-generated structures) have nothing to judge by
        if (cost <= 0)
            return NaturalType.Never;
        if (allowedCost >= cost * Settings.minimumPercentage)
            return NaturalType.Always;
        if (stuffCost > 0 && allowedCost + stuffCost >= cost * Settings.minimumPercentage && CanBeMadeFromAny(def, naturalStuff))
            return NaturalType.DependsOnStuff;
        return NaturalType.Never;
    }

    private static bool CanBeMadeFromAny(ThingDef def, List<ThingDef> stuff)
    {
        for (var i = 0; i < stuff.Count; i++)
        {
            if (stuff[i].stuffProps.CanMake(def))
                return true;
        }

        return false;
    }
}
