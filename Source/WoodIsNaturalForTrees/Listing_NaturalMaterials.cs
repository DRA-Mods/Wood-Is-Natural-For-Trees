using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace WoodIsNaturalForTrees;

// A group of the tree: a stuff category with its stuff, or (with a null category) the building
// ingredients that aren't stuff with a category.
public class MaterialGroup(StuffCategoryDef category, List<ThingDef> materials)
{
    public readonly StuffCategoryDef category = category;
    public readonly List<ThingDef> materials = materials;
    public readonly string label = category?.LabelOrDefName ?? "WoodIsNaturalOtherIngredients".Translate();
    public readonly string tooltip = category != null ? category.description : "WoodIsNaturalOtherIngredientsTooltip".Translate();

    // How many of the materials are natural, cleared by the dialog whenever the settings change
    public string status;

    public bool IsOther => category == null;
}

// One line of the tree: either a group header (Material is null) or a material inside a group.
public readonly record struct NaturalMaterialRow(MaterialGroup Group, ThingDef Material)
{
    public bool IsHeader => Material == null;
}

// Draws the tree of material groups and the materials they contain. Stuff categories have an
// on/off checkbox and their stuff a three-state one for its override. Other ingredients have
// no category default, so they get an on/off checkbox. Only visible rows are drawn.
public class Listing_NaturalMaterials(Dialog_NaturalMaterials dialog) : Listing_Tree
{
    private const float IconSize = 20f;
    private const float CheckboxSize = 20f;
    private const float StatusWidth = 150f;

    private static WoodIsNaturalForTreesSettings Settings => WoodIsNaturalForTreesMod.Settings;
    private static bool EditingDisabled => WoodIsNaturalForTreesSettings.EditingDisabled;

    // Stuff tooltips only depend on the defs, so they're built once, when first drawn
    private readonly Dictionary<NaturalMaterialRow, string> stuffTooltips = [];

    private bool searching;
    private Rect visibleRect;

    public float RowHeight => lineHeight + verticalSpacing;

    public void DrawRows(List<NaturalMaterialRow> rows, Rect visibleRect, bool searching)
    {
        this.visibleRect = visibleRect;
        this.searching = searching;

        for (var i = 0; i < rows.Count; i++)
        {
            if (CurrentRowVisibleOnScreen())
            {
                var row = rows[i];
                if (row.IsHeader)
                    DoGroup(row.Group);
                else if (row.Group.IsOther)
                    DoOtherIngredient(row.Material);
                else
                    DoStuff(row);
            }

            EndLine();
        }
    }

    private void DoGroup(MaterialGroup group)
    {
        // Open/close arrow. While searching, every matching group is shown open.
        var open = searching || dialog.IsGroupOpen(group);
        var arrowRect = new Rect(XAtIndentLevel(0), curY + (lineHeight - 18f) / 2f, 18f, 18f);
        GUI.DrawTexture(arrowRect, open ? TexButton.Collapse : TexButton.Reveal);

        LabelLeft(group.label, group.tooltip, 0, -StatusWidth);
        DrawStatus(group.status ??= "WoodIsNaturalGroupNaturalCount".Translate(group.materials.Count(m => m.CalculateIsNaturalMaterial()), group.materials.Count));

        // The whole row except the checkbox opens and closes the group
        var toggleRect = new Rect(0f, curY, LabelWidth, lineHeight);
        if (!searching && Widgets.ButtonInvisible(toggleRect))
        {
            if (open)
                SoundDefOf.TabClose.PlayOneShotOnCamera();
            else
                SoundDefOf.TabOpen.PlayOneShotOnCamera();
            dialog.ToggleOpen(group);
        }

        // Other ingredients have no category to toggle
        if (group.IsOther)
            return;

        var category = group.category;
        if (Checkbox(category.IsNatural()))
        {
            if (!Settings.thingsMadeFromStuffCategoryDef.Remove(category.defName))
                Settings.thingsMadeFromStuffCategoryDef.Add(category.defName);
            dialog.MarkChanged();
        }
    }

    private void DoStuff(NaturalMaterialRow row)
    {
        var stuff = row.Material;
        if (!stuffTooltips.TryGetValue(row, out var tooltip))
            stuffTooltips[row] = tooltip = GetStuffTooltip(row.Group.category, stuff);
        DoMaterialLabel(stuff, tooltip);

        var state = Settings.thingsMadeFromStuffDef.TryGetValue(stuff.defName, out var value)
            ? value ? MultiCheckboxState.On : MultiCheckboxState.Off
            : MultiCheckboxState.Partial;

        if (WidgetsExtended.CheckboxMulti(CheckboxRect(), state, EditingDisabled))
        {
            // The first click flips the category default, as that's the usual reason to override it.
            // The next ones go through the remaining override and back to the default.
            var categoryDefault = stuff.IsNaturalMaterialByCategory();
            if (state == MultiCheckboxState.Partial)
                Settings.thingsMadeFromStuffDef[stuff.defName] = !categoryDefault;
            else if (value != categoryDefault)
                Settings.thingsMadeFromStuffDef[stuff.defName] = categoryDefault;
            else
                Settings.thingsMadeFromStuffDef.Remove(stuff.defName);
            dialog.MarkChanged();
        }
    }

    private void DoOtherIngredient(ThingDef material)
    {
        DoMaterialLabel(material, "WoodIsNaturalOtherIngredientTooltip".Translate());

        // Without a category the default is always "not natural", so an override to natural
        // is the only one that does anything. Unchecking removes the override.
        var natural = material.CalculateIsNaturalMaterial();
        if (Checkbox(natural))
        {
            if (natural)
                Settings.thingsMadeFromStuffDef.Remove(material.defName);
            else
                Settings.thingsMadeFromStuffDef[material.defName] = true;
            dialog.MarkChanged();
        }
    }

    // An on/off checkbox in the edit area of the current row. Returns true when it was toggled.
    private bool Checkbox(bool value)
    {
        var rect = CheckboxRect();
        var newValue = value;
        Widgets.Checkbox(rect.x, rect.y, ref newValue, CheckboxSize, disabled: EditingDisabled);
        return newValue != value;
    }

    private void DoMaterialLabel(ThingDef material, string tooltip)
    {
        var iconRect = new Rect(XAtIndentLevel(1) + 18f, curY + (lineHeight - IconSize) / 2f, IconSize, IconSize);
        Widgets.DefIcon(iconRect, material, drawPlaceholder: true);

        // LabelLeft starts at XAtIndentLevel + 18, so move it past the icon
        LabelLeft(material.LabelOrDefName, tooltip, 1, -StatusWidth, leftOffset: IconSize + 4f);
        DrawStatus(GetMaterialStatus(material));
    }

    private void DrawStatus(string status)
    {
        var rect = new Rect(LabelWidth - StatusWidth, curY, StatusWidth - 6f, lineHeight);
        using (new TextBlock(TextAnchor.MiddleRight, Color.gray))
            Widgets.Label(rect, status.Truncate(rect.width));
    }

    private Rect CheckboxRect() => new(LabelWidth + (EditAreaWidth - CheckboxSize) / 2f, curY + (lineHeight - CheckboxSize) / 2f, CheckboxSize, CheckboxSize);

    private static string GetMaterialStatus(ThingDef material)
    {
        if (Settings.thingsMadeFromStuffDef.TryGetValue(material.defName, out var value))
            return value ? "WoodIsNaturalStatusNatural".Translate() : "WoodIsNaturalStatusNotNatural".Translate();
        if (!material.HasStuffCategories)
            return "WoodIsNaturalStatusNoCategoryNotNatural".Translate();
        return material.IsNaturalMaterialByCategory()
            ? "WoodIsNaturalStatusDefaultNatural".Translate()
            : "WoodIsNaturalStatusDefaultNotNatural".Translate();
    }

    private static string GetStuffTooltip(StuffCategoryDef category, ThingDef stuff)
    {
        var tooltip = "WoodIsNaturalOverrideTooltip".Translate().ToString();

        // Stuff is only natural by category if all of its categories are natural, so point out the others
        var categories = stuff.stuffProps.categories;
        if (categories.Count > 1)
        {
            var others = categories.Where(c => c != category).Select(c => c.LabelOrDefName).ToCommaList();
            tooltip = "WoodIsNaturalStuffOtherCategories".Translate(others) + "\n\n" + tooltip;
        }

        return tooltip;
    }

    private bool CurrentRowVisibleOnScreen() => visibleRect.Overlaps(new Rect(0f, curY, ColumnWidth, lineHeight));
}
