using System;
using UnityEngine;
using Verse;

namespace WoodIsNaturalForTrees;

public class Listing_ExpandedStandard : Listing_Standard
{
    public bool ButtonText(string label, string highlightTag = null, float widthPct = 1f, bool active = true)
    {
        var rect = GetRect(30f, widthPct);
        var pressed = false;

        if (BoundingRectCached == null || rect.Overlaps(BoundingRectCached.Value))
        {
            using var _ = new TextBlock(active ? GUI.color : Color.gray);
            pressed = Widgets.ButtonText(rect, label, active: active);
            if (highlightTag != null)
                UIHighlighter.HighlightOpportunity(rect, highlightTag);
        }

        Gap(verticalSpacing);
        return pressed;
    }

    public void CheckboxLabeled(string label, ref bool checkOn, string tooltip = null, float height = 0f, float labelPct = 1f, bool disabled = false)
    {
        var num = height != 0f ? height : Text.CalcHeight(label, ColumnWidth * labelPct);
        var rect = GetRect(num, labelPct);
        rect.width = Math.Min(rect.width + 24f, ColumnWidth);

        if (BoundingRectCached == null || rect.Overlaps(BoundingRectCached.Value))
        {
            if (!tooltip.NullOrEmpty())
            {
                if (Mouse.IsOver(rect))
                    Widgets.DrawHighlight(rect);
                TooltipHandler.TipRegion(rect, tooltip);
            }

            Widgets.CheckboxLabeled(rect, label, ref checkOn, disabled);
        }

        Gap(verticalSpacing);
    }

    public float SliderLabeled(string label, float val, float min, float max, float labelPct = 0.5f, string tooltip = null, bool disabled = false)
    {
        var rect = GetRect(30f);

        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(rect.LeftPart(labelPct), label);
        if (tooltip != null)
            TooltipHandler.TipRegion(rect.LeftPart(labelPct), tooltip);
        Text.Anchor = TextAnchor.UpperLeft;

        var color = GUI.color;
        GUI.color = Widgets.InactiveColor;;
        var num = Widgets.HorizontalSlider(rect.RightPart(1f - labelPct), val, min, max, true);
        GUI.color = color;

        Gap(verticalSpacing);

        return disabled ? val : num;
    }
}