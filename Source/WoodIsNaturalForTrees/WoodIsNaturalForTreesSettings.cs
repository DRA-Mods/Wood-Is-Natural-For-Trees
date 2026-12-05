using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace WoodIsNaturalForTrees;

public class WoodIsNaturalForTreesSettings : ModSettings
{
    public float minimumPercentage = 0.75f;
    public HashSet<string> thingsMadeFromStuffCategoryDef = [nameof(StuffCategoryDefOf.Woody)];
    public Dictionary<string, bool> thingsMadeFromStuffDef = [];
    private bool anythingChanged = false;

    public override void ExposeData()
    {
        base.ExposeData();

        Scribe_Values.Look(ref minimumPercentage, nameof(minimumPercentage), 0.75f);
        Scribe_Collections.Look(ref thingsMadeFromStuffCategoryDef, nameof(thingsMadeFromStuffCategoryDef), LookMode.Value);
        Scribe_Collections.Look(ref thingsMadeFromStuffDef, nameof(thingsMadeFromStuffDef), LookMode.Value, LookMode.Value);

        thingsMadeFromStuffCategoryDef ??= [nameof(StuffCategoryDefOf.Woody)];
        thingsMadeFromStuffCategoryDef.RemoveWhere(x => x == null);

        thingsMadeFromStuffDef ??= [];
        thingsMadeFromStuffDef.RemoveAll(x => x.Key == null);

        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            thingsMadeFromStuffCategoryDef.RemoveWhere(x => !DefDatabase<StuffCategoryDef>.AllDefsListForReading.Any(def => def.defName == x));
            thingsMadeFromStuffDef.RemoveAll(x => DefDatabase<ThingDef>.AllDefsListForReading.FirstOrDefault(def => def.defName == x.Key) is not { IsStuff: true });
        }
    }

    public void DoSettingsWindowContents(Rect inRect)
    {
        var listing = new Listing_ExpandedStandard();
        listing.Begin(inRect);
        listing.ColumnWidth = inRect.width - 20f;

        if (Current.Game != null)
        {
            using (new TextBlock(Color.red))
                listing.Label("WoodIsNaturalCannotModifyWhenRunningGame".Translate());
        }

        var newValue = listing.SliderLabeled("WoodIsNaturalMinimumPercentage".Translate(), minimumPercentage, 0f, 1f, tooltip: "WoodIsNaturalMinimumPercentageTooltip".Translate(), disabled: Current.Game != null);
        if (newValue != minimumPercentage)
        {
            minimumPercentage = newValue;
            anythingChanged = true;
        }

        listing.Label("WoodIsNaturalAllowedTypes".Translate());

        foreach (var def in DefDatabase<StuffCategoryDef>.AllDefs)
        {
            var value = thingsMadeFromStuffCategoryDef.Contains(def.defName);
            var currentValue = value;
            listing.CheckboxLabeled(def.label.CapitalizeFirst(), ref value, disabled: Current.Game != null);

            if (currentValue == value) continue;
            if (currentValue)
                thingsMadeFromStuffCategoryDef.Remove(def.defName);
            else
                thingsMadeFromStuffCategoryDef.Add(def.defName);

            anythingChanged = true;
        }

        listing.End();
    }

    public void ApplyChangesIfNeeded()
    {
        if (!anythingChanged || Current.Game != null)
            return;

        anythingChanged = false;
        WoodIsNaturalForTreesMod.RegenerateDefData();
    }
}
