using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace WoodIsNaturalForTrees;

// Settings dialog that lists materials as a tree. Stuff is grouped by its categories, each of which
// can be marked as natural, and each stuff can override its category default. Building ingredients
// without categories go into a last group, where they can only be turned natural one by one.
// Editing is disabled while a game is running, same as the rest of the settings.
public class Dialog_NaturalMaterials : Window
{
    private const float ButtonWidth = 150f;
    private const float BottomButtonHeight = 35f;

    // Categories sorted by label, each with its stuff sorted by label, followed by the group of
    // other ingredients if there are any.
    private readonly List<MaterialGroup> groups = [];

    private readonly HashSet<MaterialGroup> openGroups = [];
    private readonly List<NaturalMaterialRow> rows = [];
    private readonly QuickSearchWidget search = new();
    private readonly Listing_NaturalMaterials listing;
    private Vector2 scrollPos;

    private static WoodIsNaturalForTreesSettings Settings => WoodIsNaturalForTreesMod.Settings;
    private static bool EditingDisabled => WoodIsNaturalForTreesSettings.EditingDisabled;

    public override Vector2 InitialSize => new(650f, 750f);

    public Dialog_NaturalMaterials()
    {
        doCloseButton = true;
        doCloseX = true;
        absorbInputAroundWindow = true;
        closeOnClickedOutside = false;

        var allStuff = SortByLabel(DefDatabase<ThingDef>.AllDefs.Where(x => x.IsStuff));
        foreach (var category in SortByLabel(DefDatabase<StuffCategoryDef>.AllDefs))
            groups.Add(new MaterialGroup(category, [.. allStuff.Where(x => x.stuffProps.categories?.Contains(category) == true)]));

        var otherIngredients = FindOtherIngredients();
        if (otherIngredients.Count > 0)
            groups.Add(new MaterialGroup(null, otherIngredients));

        listing = new Listing_NaturalMaterials(this) { lineHeight = 24f };
        RebuildRows();
    }

    private static List<T> SortByLabel<T>(IEnumerable<T> defs) where T : Def
        => [.. defs.OrderBy(x => x.LabelOrDefName, StringComparer.CurrentCultureIgnoreCase)];

    // Items in the cost lists of buildings (the same ones RegenerateDefData classifies)
    // that aren't stuff with a category, so they aren't listed under any category.
    // Stuff without categories that no building uses (like Anomaly's labyrinth 'gray') is left out.
    private static List<ThingDef> FindOtherIngredients()
    {
        var result = new HashSet<ThingDef>();

        foreach (var def in DefDatabase<ThingDef>.AllDefs)
        {
            if (!def.IsClassifiedBuilding)
                continue;

            AddIngredients(def.costList);
            AddIngredients(def.costListForDifficulty?.costList);
        }

        return SortByLabel(result);

        void AddIngredients(List<ThingDefCountClass> costList)
        {
            if (costList == null)
                return;

            foreach (var cost in costList)
            {
                if (cost.thingDef is { category: ThingCategory.Item, HasStuffCategories: false } material)
                    result.Add(material);
            }
        }
    }

    public bool IsGroupOpen(MaterialGroup group) => openGroups.Contains(group);

    public void ToggleOpen(MaterialGroup group)
    {
        if (!openGroups.Remove(group))
            openGroups.Add(group);
        RebuildRows();
    }

    public void MarkChanged()
    {
        Settings.anythingChanged = true;
        foreach (var group in groups)
            group.status = null;
    }

    public override void DoWindowContents(Rect inRect)
    {
        var curY = inRect.y;

        using (new TextBlock(GameFont.Medium))
        {
            var title = "WoodIsNaturalMaterialsTitle".Translate();
            var height = Text.CalcHeight(title, inRect.width);
            Widgets.Label(new Rect(inRect.x, curY, inRect.width, height), title);
            curY += height + 4f;
        }

        string description = (EditingDisabled ? "WoodIsNaturalCannotModifyWhenRunningGame" : "WoodIsNaturalMaterialsDescription").Translate();
        using (new TextBlock(EditingDisabled ? Color.red : Color.gray))
        {
            var height = Text.CalcHeight(description, inRect.width);
            Widgets.Label(new Rect(inRect.x, curY, inRect.width, height), description);
            curY += height + 8f;
        }

        // Search on the left, reset buttons on the right
        const float searchHeight = QuickSearchWidget.WidgetHeight;
        search.OnGUI(new Rect(inRect.x, curY, inRect.width - (ButtonWidth + 6f) * 2f - 4f, searchHeight), RebuildRows);

        var buttonRect = new Rect(inRect.xMax - ButtonWidth, curY, ButtonWidth, searchHeight);
        if (DoButton(buttonRect, "WoodIsNaturalClearOverrides".Translate()))
        {
            Settings.thingsMadeFromStuffDef.Clear();
            MarkChanged();
        }

        buttonRect.x -= ButtonWidth + 6f;
        if (DoButton(buttonRect, "WoodIsNaturalResetCategories".Translate()))
        {
            Settings.ResetStuffCategories();
            MarkChanged();
        }

        curY += searchHeight + 8f;

        var outRect = new Rect(inRect.x, curY, inRect.width, inRect.yMax - curY - BottomButtonHeight - 10f);
        Widgets.DrawMenuSection(outRect);
        outRect = outRect.ContractedBy(1f);

        var viewRect = new Rect(0f, 0f, outRect.width - 16f, rows.Count * listing.RowHeight);
        Widgets.BeginScrollView(outRect, ref scrollPos, viewRect);

        var visibleRect = new Rect(0f, scrollPos.y, viewRect.width, outRect.height);
        listing.Begin(viewRect);
        listing.DrawRows(rows, visibleRect, search.filter.Active);
        listing.End();

        Widgets.EndScrollView();
    }

    // ButtonText never reports a press while inactive
    private static bool DoButton(Rect rect, string label)
    {
        using (new TextBlock(EditingDisabled ? Widgets.InactiveColor : Color.white))
            return Widgets.ButtonText(rect, label, active: !EditingDisabled);
    }

    public override void PostClose()
    {
        base.PostClose();

        // The mod settings window writes the settings when it closes as well,
        // but write them here too in case it was closed before this one.
        if (Settings.anythingChanged)
            LoadedModManager.GetMod<WoodIsNaturalForTreesMod>()?.WriteSettings();
    }

    private void RebuildRows()
    {
        rows.Clear();
        var filter = search.filter;

        foreach (var group in groups)
        {
            // While searching, a category matching the search shows all of its materials,
            // otherwise it's only shown if some of its materials match, with only those.
            var categoryMatches = filter.Active && !group.IsOther && filter.Matches(group.label);
            var headerIndex = rows.Count;
            rows.Add(new NaturalMaterialRow(group, null));

            if (filter.Active || openGroups.Contains(group))
            {
                foreach (var def in group.materials)
                {
                    if (!filter.Active || categoryMatches || filter.Matches(def.LabelOrDefName))
                        rows.Add(new NaturalMaterialRow(group, def));
                }
            }

            if (filter.Active && !categoryMatches && rows.Count == headerIndex + 1)
                rows.RemoveAt(headerIndex);
        }

        search.noResultsMatched = filter.Active && rows.Count == 0;
    }
}
