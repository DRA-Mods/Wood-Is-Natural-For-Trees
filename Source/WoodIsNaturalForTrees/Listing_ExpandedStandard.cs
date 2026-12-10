using UnityEngine;
using Verse;

namespace WoodIsNaturalForTrees;

public class Listing_ExpandedStandard : Listing_Standard
{
    public float SliderLabeled(string label, float val, float min, float max, float labelPct = 0.5f, string tooltip = null, bool disabled = false)
    {
        var rect = GetRect(30f);

        using (new TextBlock(TextAnchor.MiddleLeft))
            Widgets.Label(rect.LeftPart(labelPct), label);
        if (tooltip != null)
            TooltipHandler.TipRegion(rect.LeftPart(labelPct), tooltip);

        float num;
        using (new TextBlock(disabled ? Widgets.InactiveColor : GUI.color))
            num = Widgets.HorizontalSlider(rect.RightPart(1f - labelPct), val, min, max, true);

        Gap(verticalSpacing);

        return disabled ? val : num;
    }
}
