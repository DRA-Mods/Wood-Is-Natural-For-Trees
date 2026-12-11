using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace WoodIsNaturalForTrees;

public static class WidgetsExtended
{
    // A button that's greyed out while disabled. ButtonText never reports a press while inactive.
    public static bool ButtonText(Rect rect, string label, bool disabled)
    {
        using (new TextBlock(disabled ? Widgets.InactiveColor : Color.white))
            return Widgets.ButtonText(rect, label, active: !disabled);
    }

    public static Texture2D CheckboxTexture(MultiCheckboxState state) => state switch
    {
        MultiCheckboxState.On => Widgets.CheckboxOnTex,
        MultiCheckboxState.Off => Widgets.CheckboxOffTex,
        _ => Widgets.CheckboxPartialTex
    };
}

// Draws checkboxes that can be clicked, or dragged from to paint their new state onto the others the mouse
// passes over. Vanilla has checkbox painting too, but it only paints on and off, while the stuff overrides
// need the partial state as well and their own click cycle. Keep one instance per window, and call
// EndPainting after drawing its checkboxes each frame.
public class CheckboxPainter
{
    // The state being painted while the mouse button is held after dragging from a checkbox, or null
    private MultiCheckboxState? paintingState;

    // clickedState is the state a click changes the checkbox to. Checkboxes without a partial state
    // (canBePartial false) ignore painting the partial state. Returns the state to change to, or null
    // when there's no change. The disabled state only draws the checkbox. In a scroll view, pass its visible
    // area as visibleRect, so a partly visible checkbox isn't painted while the mouse is outside the view.
    public MultiCheckboxState? Checkbox(Rect rect, MultiCheckboxState state, MultiCheckboxState clickedState, bool disabled, bool canBePartial = true, Rect? visibleRect = null)
    {
        var texture = WidgetsExtended.CheckboxTexture(state);
        if (disabled)
        {
            using (new TextBlock(Widgets.InactiveColor))
                GUI.DrawTexture(rect, texture);
            return null;
        }

        MouseoverSounds.DoRegion(rect);

        MultiCheckboxState? newState = null;
        var result = Widgets.ButtonImageDraggable(rect, texture);
        if (result is Widgets.DraggableResult.Pressed or Widgets.DraggableResult.Dragged)
        {
            newState = clickedState;
            // Dragging off a checkbox changes it like a click, then paints that state onto the others
            if (result == Widgets.DraggableResult.Dragged)
                paintingState = clickedState;
        }
        else if (paintingState is { } painted && Input.GetMouseButton(0) && Mouse.IsOver(rect)
                 && (visibleRect?.Contains(Event.current.mousePosition) ?? true) && (canBePartial || painted != MultiCheckboxState.Partial))
        {
            newState = painted;
        }

        if (newState == null || newState == state)
            return null;

        if (newState == MultiCheckboxState.On)
            SoundDefOf.Checkbox_TurnedOn.PlayOneShotOnCamera();
        else
            SoundDefOf.Checkbox_TurnedOff.PlayOneShotOnCamera();
        return newState;
    }

    // Stops painting once the mouse button is released, and shows the painted state at the cursor otherwise
    public void EndPainting()
    {
        if (paintingState == null)
            return;

        if (!Input.GetMouseButton(0) || Event.current.rawType == EventType.MouseUp)
        {
            paintingState = null;
            return;
        }

        // Placed by the mouse position on screen. Without a custom rect, vanilla places it by
        // Event.current.mousePosition, which inside a window is relative to that window, while the
        // icon is drawn in its own window placed on screen, so it ended up offset by the window's position.
        var mouseRect = new Rect(UI.MousePositionOnUIInverted + new Vector2(8f, 8f), new Vector2(32f, 32f));
        GenUI.DrawMouseAttachment(WidgetsExtended.CheckboxTexture(paintingState.Value), customRect: mouseRect);
    }
}
