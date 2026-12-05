using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace WoodIsNaturalForTrees;

public class WoodIsNaturalForTreesMod : Mod
{
    internal static Harmony Harmony { get; } = new("Dra.WoodIsNaturalForTrees");

    public static WoodIsNaturalForTreesSettings Settings { get; private set; }

    public WoodIsNaturalForTreesMod(ModContentPack content) : base(content)
    {
        LongEventHandler.ExecuteWhenFinished(() =>
        {
            Settings = GetSettings<WoodIsNaturalForTreesSettings>();
            RegenerateDefData();
        });

        Harmony.PatchAll(Assembly.GetExecutingAssembly());
    }

    public override void DoSettingsWindowContents(Rect inRect) => Settings.DoSettingsWindowContents(inRect);

    public override string SettingsCategory() => "Wood Is Natural (For Trees)";

    public override void WriteSettings()
    {
        base.WriteSettings();
        Settings.ApplyChangesIfNeeded();
    }

    internal static void RegenerateDefData()
    {
        // Cache whether each stuff is natural first, as the building pass below and
        // the per-building checks during the game both read it.
        Parallel.ForEach(DefDatabase<ThingDef>.AllDefsListForReading, x =>
        {
            x?.stuffProps?.IsNatural() = x.IsStuffNatural();
        });

        // Cache if a building is natural, not, or depends on stuff.
        // Needs a second pass, since this data depends on the data set in first pass.
        Parallel.ForEach(DefDatabase<ThingDef>.AllDefsListForReading, x =>
        {
            if (x?.building == null || x.category != ThingCategory.Building)
                return;

            // Read the fields directly instead of the CostList/CostStuffCount properties.
            // Those pick a variant based on the current difficulty, while both variants
            // need classifying here so the game can switch between them at any time.
            x.building.IsNatural() = Classify(x, x.costList, x.costStuffCount);

            if (x.costListForDifficulty != null)
            {
                var forDifficulty = x.costListForDifficulty;
                forDifficulty.IsNatural() = Classify(x, forDifficulty.costList, forDifficulty.costStuffCount);
            }
        });
    }

    private static NaturalType Classify(ThingDef def, List<ThingDefCountClass> costList, int costStuffCount)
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
                if (thingCost.thingDef?.stuffProps?.IsNatural() == true)
                    allowedCost += thingCost.count;
            }
        }

        // Buildings without any cost (ruins, map-generated structures) have nothing to judge by
        if (cost <= 0)
            return NaturalType.Never;
        if (allowedCost >= cost * Settings.minimumPercentage)
            return NaturalType.Always;
        if (stuffCost > 0 && allowedCost + stuffCost >= cost * Settings.minimumPercentage && def.stuffCategories.IsAnyNatural())
            return NaturalType.DependsOnStuff;
        return NaturalType.Never;
    }
}
