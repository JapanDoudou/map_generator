using Godot;

namespace MapGenerator.Editor.Generation;

internal static class MapControls
{
    internal const float ZoomStep = 1.25f;

    internal static void Handle(MapView view, InputEvent input)
    {
        switch (input)
        {
            case InputEventMagnifyGesture gesture:
                // Godot supplies the focus in local coordinates, even after zooming.
                view.Zoom(gesture.Position, gesture.Factor);
                view.AcceptEvent();
                break;
            case InputEventMouseButton { Pressed: true } button:
                HandleButton(view, button);
                break;
            case InputEventMouseMotion motion:
                if (motion.ButtonMask.HasFlag(MouseButtonMask.Left))
                    view.Drag(motion.Relative);
                view.InspectAt(motion.Position);
                break;
        }
    }

    private static void HandleButton(MapView view, InputEventMouseButton button)
    {
        switch (button.ButtonIndex)
        {
            case MouseButton.Right:
                view.TreeActionAt(button.Position, button.ShiftPressed);
                break;
            case MouseButton.WheelUp:
                view.Zoom(button.Position, ZoomStep);
                break;
            case MouseButton.WheelDown:
                view.Zoom(button.Position, 1 / ZoomStep);
                break;
        }
    }
}
