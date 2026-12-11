using UnityEngine;
using Verse;

namespace WoodIsNaturalForTrees;

public class Listing_ExpandedStandard : Listing_Standard
{
    private const float SliderValueWidth = 50f;
    private const float SliderLabelGap = 10f;

    // A label sized to its text, then a slider from 0% to 100%, then the current value.
    // The value is rounded to whole percentages.
    public float SliderPercentLabeled(string label, float val, string tooltip = null, bool disabled = false)
    {
        // A label longer than half the row wraps, and the row grows taller to fit it
        var labelWidth = Mathf.Min(Text.CalcSize(label).x, ColumnWidth / 2f);
        var rect = GetRect(Mathf.Max(30f, Text.CalcHeight(label, labelWidth)));

        var labelRect = rect.LeftPartPixels(labelWidth);
        using (new TextBlock(TextAnchor.MiddleLeft))
            Widgets.Label(labelRect, label);
        if (tooltip != null)
            TooltipHandler.TipRegion(labelRect, tooltip);

        var valueRect = rect.RightPartPixels(SliderValueWidth);
        using (new TextBlock(TextAnchor.MiddleRight))
            Widgets.Label(valueRect, val.ToStringPercent());

        var sliderRect = new Rect(labelRect.xMax + SliderLabelGap, rect.y, valueRect.x - labelRect.xMax - SliderLabelGap * 2f, rect.height);
        float num;
        using (new TextBlock(disabled ? Widgets.InactiveColor : GUI.color))
            num = Widgets.HorizontalSlider(sliderRect, val, 0f, 1f, true, roundTo: 0.01f);

        Gap(verticalSpacing);

        // The slider rounds every value it's given, so only take its result when it moved to another
        // whole percent. Otherwise a saved value that isn't a whole percent would count as a change.
        if (disabled || Mathf.RoundToInt(num * 100f) == Mathf.RoundToInt(val * 100f))
            return val;
        return num;
    }

    private const float ButtonPadding = 40f;
    private const float ButtonGap = 10f;

    private const float ButtonHeight = 30f;

    // Reserves space for centered buttons sized to their labels, which can be of any length after translation.
    // They share one row when they fit, and get a row each otherwise. A label wider than the whole
    // column wraps, and its button grows taller to fit it.
    public Rect[] CenteredButtons(params string[] labels)
    {
        var widths = new float[labels.Length];
        var total = ButtonGap * (labels.Length - 1);
        for (var i = 0; i < labels.Length; i++)
        {
            widths[i] = Text.CalcSize(labels[i]).x + ButtonPadding;
            total += widths[i];
        }

        // Decided before capping the widths, so a single label that's too wide also wraps
        var fitsOneRow = total <= ColumnWidth;
        for (var i = 0; i < widths.Length; i++)
            widths[i] = Mathf.Min(widths[i], ColumnWidth);

        var rects = new Rect[labels.Length];
        if (fitsOneRow)
        {
            var row = GetRect(ButtonHeight);
            var x = row.x + (row.width - total) / 2f;
            for (var i = 0; i < labels.Length; i++)
            {
                rects[i] = new Rect(x, row.y, widths[i], row.height);
                x += widths[i] + ButtonGap;
            }
        }
        else
        {
            for (var i = 0; i < labels.Length; i++)
            {
                if (i > 0)
                    Gap(verticalSpacing);
                var height = Mathf.Max(ButtonHeight, Text.CalcHeight(labels[i], widths[i] - ButtonPadding) + 10f);
                var row = GetRect(height);
                rects[i] = new Rect(0f, row.y, widths[i], height).CenteredOnXIn(row);
            }
        }

        Gap(verticalSpacing);
        return rects;
    }
}
