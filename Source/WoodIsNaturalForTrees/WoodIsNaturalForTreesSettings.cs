using System.Collections.Generic;
using Multiplayer.API;
using RimWorld;
using UnityEngine;
using Verse;

namespace WoodIsNaturalForTrees;

public class WoodIsNaturalForTreesSettings : ModSettings
{
    private const float DefaultMinimumPercentage = 0.75f;
    private static HashSet<string> DefaultCategories() => [nameof(StuffCategoryDefOf.Woody)];

    // Locked in Multiplayer, where every player has to keep the same settings for the game to stay in sync.
    // Multiplayer checks that the settings files match on join, so they only need to stay unchanged after that.
    public static bool EditingDisabled => MP.IsInMultiplayer;

    public float minimumPercentage = DefaultMinimumPercentage;
    public HashSet<string> thingsMadeFromStuffCategoryDef = DefaultCategories();
    // Per-material overrides, for stuff and other building ingredients alike.
    // The name is kept from when only stuff was supported, so existing settings still load.
    public Dictionary<string, bool> thingsMadeFromStuffDef = [];
    internal bool anythingChanged;

    public override void ExposeData()
    {
        base.ExposeData();

        Scribe_Values.Look(ref minimumPercentage, nameof(minimumPercentage), DefaultMinimumPercentage);
        Scribe_Collections.Look(ref thingsMadeFromStuffCategoryDef, nameof(thingsMadeFromStuffCategoryDef), LookMode.Value);
        Scribe_Collections.Look(ref thingsMadeFromStuffDef, nameof(thingsMadeFromStuffDef), LookMode.Value, LookMode.Value);

        thingsMadeFromStuffCategoryDef ??= DefaultCategories();
        thingsMadeFromStuffCategoryDef.RemoveWhere(x => x == null);
        thingsMadeFromStuffDef ??= [];

        // Names of defs that aren't loaded (for example from a disabled mod) are kept,
        // so the settings for them come back when the mod is enabled again.
    }

    public void DoSettingsWindowContents(Rect inRect)
    {
        var listing = new Listing_ExpandedStandard();
        listing.Begin(inRect);
        listing.ColumnWidth = inRect.width - 20f;

        if (EditingDisabled)
        {
            using (new TextBlock(Color.red))
                listing.Label("WoodIsNaturalCannotModifyInMultiplayer".Translate());
        }

        var newValue = listing.SliderLabeled("WoodIsNaturalMinimumPercentage".Translate(), minimumPercentage, 0f, 1f, tooltip: "WoodIsNaturalMinimumPercentageTooltip".Translate(), disabled: EditingDisabled);
        if (newValue != minimumPercentage)
        {
            minimumPercentage = newValue;
            anythingChanged = true;
        }

        listing.GapLine();

        if (listing.ButtonText("WoodIsNaturalMaterialsButton".Translate(LoadedCategoryCount(), LoadedOverrideCount())))
            Find.WindowStack.Add(new Dialog_NaturalMaterials());

        listing.End();
    }

    // The counts shown in the settings window leave out defs that aren't loaded
    private int LoadedCategoryCount()
    {
        var count = 0;
        foreach (var defName in thingsMadeFromStuffCategoryDef)
        {
            if (DefDatabase<StuffCategoryDef>.GetNamedSilentFail(defName) != null)
                count++;
        }

        return count;
    }

    private int LoadedOverrideCount()
    {
        var count = 0;
        foreach (var defName in thingsMadeFromStuffDef.Keys)
        {
            if (DefDatabase<ThingDef>.GetNamedSilentFail(defName) is { category: ThingCategory.Item })
                count++;
        }

        return count;
    }

    public void ResetStuffCategories() => thingsMadeFromStuffCategoryDef = DefaultCategories();

    public void ApplyChangesIfNeeded()
    {
        if (!anythingChanged || EditingDisabled)
            return;

        anythingChanged = false;
        WoodIsNaturalForTreesMod.RegenerateDefData();
    }
}
