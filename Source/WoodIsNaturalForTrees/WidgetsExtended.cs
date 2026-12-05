using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace WoodIsNaturalForTrees;

public static class WidgetsExtended
{
    public static bool CheckboxMultiManual(Vector2 topLeft, MultiCheckboxState state, float size = 24f, bool paintable = false, bool disabled = false)
        => CheckboxMultiManual(new Rect(topLeft.x, topLeft.y, size, size), state, paintable, disabled);

    public static bool CheckboxMultiManual(float x, float y, MultiCheckboxState state, float size = 24f, bool paintable = false, bool disabled = false)
        => CheckboxMultiManual(new Rect(x, y, size, size), state, paintable, disabled);

    public static bool CheckboxMultiManual(Rect rect, MultiCheckboxState state, bool paintable = false, bool disabled = false)
    {
        var texture2D = state switch
        {
            MultiCheckboxState.On => Widgets.CheckboxOnTex,
            MultiCheckboxState.Off => Widgets.CheckboxOffTex,
            _ => Widgets.CheckboxPartialTex
        };

        MouseoverSounds.DoRegion(rect);

        var multiCheckboxState = state == MultiCheckboxState.Off ? MultiCheckboxState.On : MultiCheckboxState.Off;
        var stateChanged = false;

        Widgets.DraggableResult draggableResult;
        using (new TextBlock(disabled ? GUI.color : Widgets.InactiveColor))
            draggableResult = Widgets.ButtonImageDraggable(rect, texture2D);

        if (!disabled)
        {
            if (paintable && draggableResult == Widgets.DraggableResult.Dragged)
            {
                Widgets.checkboxPainting = true;
                Widgets.checkboxPaintingState = multiCheckboxState == MultiCheckboxState.On;
                stateChanged = true;
            }
            else if (draggableResult.AnyPressed())
            {
                stateChanged = true;
            }
            else if (paintable && Widgets.checkboxPainting && Mouse.IsOver(rect))
            {
                multiCheckboxState = Widgets.checkboxPaintingState ? MultiCheckboxState.On : MultiCheckboxState.Off;
                if (state != multiCheckboxState)
                    stateChanged = true;
            }
        }

        if (!stateChanged)
            return false;

        if (multiCheckboxState == MultiCheckboxState.On)
            SoundDefOf.Checkbox_TurnedOn.PlayOneShotOnCamera();
        else
            SoundDefOf.Checkbox_TurnedOff.PlayOneShotOnCamera();

        return true;
    }
}