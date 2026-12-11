using System.Collections.Generic;
using Multiplayer.API;
using RimWorld;
using UnityEngine;
using Verse;

namespace WoodIsNaturalForTrees;

public class WoodIsNaturalForTreesSettings : ModSettings
{
    private const float DefaultMinimumPercentage = 0.75f;
    private const float MaxContentWidth = 600f;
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
        // Vanilla's settings window is far wider than these few rows need, so keep them in a centered column
        inRect = inRect.MiddlePartPixels(Mathf.Min(inRect.width, MaxContentWidth), inRect.height);

        var listing = new Listing_ExpandedStandard();
        listing.Begin(inRect);

        if (EditingDisabled)
        {
            using (new TextBlock(Color.red))
                listing.Label("WoodIsNaturalCannotModifyInMultiplayer".Translate());
        }

        var newValue = listing.SliderPercentLabeled("WoodIsNaturalMinimumPercentage".Translate(), minimumPercentage, tooltip: "WoodIsNaturalMinimumPercentageTooltip".Translate(), disabled: EditingDisabled);
        if (newValue != minimumPercentage)
        {
            minimumPercentage = newValue;
            anythingChanged = true;
        }

        listing.GapLine();

        var loadedCategories = LoadedCategoryCount();
        var loadedOverrides = LoadedOverrideCount();
        var materialsLabel = "WoodIsNaturalMaterialsButton".Translate(loadedCategories, loadedOverrides);
        // The clear button is only shown when there's something to remove
        var unloadedCount = thingsMadeFromStuffCategoryDef.Count + thingsMadeFromStuffDef.Count - loadedCategories - loadedOverrides;
        string clearLabel = unloadedCount > 0 ? "WoodIsNaturalClearUnloaded".Translate(unloadedCount) : null;

        var rects = clearLabel == null
            ? listing.CenteredButtons(materialsLabel)
            : listing.CenteredButtons(materialsLabel, clearLabel);

        if (Widgets.ButtonText(rects[0], materialsLabel))
            Find.WindowStack.Add(new Dialog_NaturalMaterials());

        if (clearLabel != null)
        {
            var clearRect = rects[1];
            TooltipHandler.TipRegion(clearRect, "WoodIsNaturalClearUnloadedTooltip".Translate());
            if (WidgetsExtended.ButtonText(clearRect, clearLabel, EditingDisabled))
            {
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                    "WoodIsNaturalClearUnloadedConfirm".Translate(unloadedCount),
                    ClearUnloaded,
                    destructive: true));
            }
        }

        listing.End();
    }

    private static bool IsLoadedCategory(string defName) => DefDatabase<StuffCategoryDef>.GetNamedSilentFail(defName) != null;

    // Overrides only apply to items, so one for a def that isn't an item counts as unloaded too
    private static bool IsLoadedOverride(string defName) => DefDatabase<ThingDef>.GetNamedSilentFail(defName) is { category: ThingCategory.Item };

    // The counts shown in the settings window leave out defs that aren't loaded
    private int LoadedCategoryCount()
    {
        var count = 0;
        foreach (var defName in thingsMadeFromStuffCategoryDef)
        {
            if (IsLoadedCategory(defName))
                count++;
        }

        return count;
    }

    private int LoadedOverrideCount()
    {
        var count = 0;
        foreach (var defName in thingsMadeFromStuffDef.Keys)
        {
            if (IsLoadedOverride(defName))
                count++;
        }

        return count;
    }

    // Removes the names of defs that aren't loaded, which are otherwise kept in case their mod comes back.
    // None of them affect the current classification, so the def data doesn't need regenerating.
    private void ClearUnloaded()
    {
        if (EditingDisabled)
            return;

        thingsMadeFromStuffCategoryDef.RemoveWhere(x => !IsLoadedCategory(x));
        thingsMadeFromStuffDef.RemoveAll(x => !IsLoadedOverride(x.Key));
        Write();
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
