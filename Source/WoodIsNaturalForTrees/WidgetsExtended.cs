using UnityEngine;
using Verse;

namespace WoodIsNaturalForTrees;

public static class WidgetsExtended
{
    // Vanilla CheckboxMulti, plus a disabled state that only draws the checkbox.
    // Returns true when the checkbox was clicked.
    public static bool CheckboxMulti(Rect rect, MultiCheckboxState state, bool disabled)
    {
        if (!disabled)
            return Widgets.CheckboxMulti(rect, state) != state;

        var texture = state switch
        {
            MultiCheckboxState.On => Widgets.CheckboxOnTex,
            MultiCheckboxState.Off => Widgets.CheckboxOffTex,
            _ => Widgets.CheckboxPartialTex
        };
        using (new TextBlock(Widgets.InactiveColor))
            GUI.DrawTexture(rect, texture);
        return false;
    }
}
