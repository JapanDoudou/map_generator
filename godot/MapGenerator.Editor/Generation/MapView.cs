using System;
using Godot;

namespace MapGenerator.Editor.Generation;

public partial class MapView : TextureRect
{
    [Export] public Image Pixels { get; set; } = null!;
    private MapFrame? map;
    public event Action<string>? Inspected;
    public event Action<float>? ZoomChanged;

    public void ShowMap(MapFrame frame, byte[] colors)
    {
        if (map != frame)
            ResetView();
        map = frame;
        int side = frame.Request.Side;
        Pixels.SetData(side, side, false, Image.Format.Rgb8, colors);
        ((ImageTexture)Texture).SetImage(Pixels);
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (map == null)
            return;
        if (@event is InputEventMouseButton { Pressed: true } button)
        {
            if (button.ButtonIndex == MouseButton.WheelUp)
                Zoom(button.Position, 1.25f);
            if (button.ButtonIndex == MouseButton.WheelDown)
                Zoom(button.Position, 0.8f);
        }
        if (@event is not InputEventMouseMotion motion)
            return;
        if (motion.ButtonMask.HasFlag(MouseButtonMask.Left))
            Pan(Position + motion.Relative * Scale);
        float side = Math.Min(Size.X, Size.Y);
        var tile = (motion.Position - (Size - Vector2.One * side) / 2) * map.Request.Side / side;
        if (tile.X < 0 || tile.Y < 0 || tile.X >= map.Request.Side || tile.Y >= map.Request.Side)
            return;
        int index = (int)tile.Y * map.Request.Side + (int)tile.X;
        int region = map.Regions[index];
        string place = region == 0 ? "Océan" : $"Continent {region}";
        Inspected?.Invoke($"X {(int)tile.X}    Y {(int)tile.Y}     ·     {place}     ·     {map.Heights[index]} m");
    }

    public void ZoomIn() => Zoom((Size / 2 - Position) / Scale, 1.25f);
    public void ZoomOut() => Zoom((Size / 2 - Position) / Scale, 0.8f);
    public void ResetView()
    {
        Scale = Vector2.One;
        Position = Vector2.Zero;
        ZoomChanged?.Invoke(1);
    }

    private void Zoom(Vector2 focus, float factor)
    {
        var before = Scale;
        Scale = Vector2.One * Math.Clamp(Scale.X * factor, 1, 12);
        Pan(Position + focus * (before - Scale));
        ZoomChanged?.Invoke(Scale.X);
    }

    private void Pan(Vector2 target) => Position = target.Clamp(Size - Size * Scale, Vector2.Zero);
}
