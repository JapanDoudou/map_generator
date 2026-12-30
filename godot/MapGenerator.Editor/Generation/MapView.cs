using System;
using Godot;

namespace MapGenerator.Editor.Generation;

public partial class MapView : TextureRect
{
    [Export] public Image Pixels { get; set; } = null!;
    [Export] public Image PreviewPixels { get; set; } = null!;
    private const float MaximumZoom = 12;
    private EntityView? entities;
    private MapFrame? map;
    private TextureRect preview = null!;

    public override void _Ready() => preview = GetNode<TextureRect>("%Preview");

    internal void ShowPreview(PreviewStage stage, byte[] colors)
    {
        PreviewPixels.SetData(stage.Width, stage.Height, false, Image.Format.Rgb8, colors);
        var texture = (ImageTexture)preview.Texture;
        if (texture.GetWidth() == stage.Width && texture.GetHeight() == stage.Height)
            texture.Update(PreviewPixels);
        else
            texture.SetImage(PreviewPixels);
        preview.Visible = true;
    }

    internal void EndPreview() => preview.Visible = false;

    internal event Action<int, bool>? TreeRequested;
    public event Action<string>? Inspected;
    public event Action<float>? ZoomChanged;

    internal void ShowCity(int side, byte[] colors)
    {
        ResetView();
        SetPixels(side, colors);
    }

    public void ShowMap(MapFrame frame, byte[] colors, EntityView? entityView = null)
    {
        if (map == null || !map.Request.SameTerrain(frame.Request))
            ResetView();
        entities = entityView;
        map = frame;
        SetPixels(frame.Request.Side, colors);
    }

    private void SetPixels(int side, byte[] colors)
    {
        Pixels.SetData(side, side, false, Image.Format.Rgb8, colors);
        ((ImageTexture)Texture).SetImage(Pixels);
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (Pixels.IsEmpty() || preview.Visible)
            return;
        if (@event is InputEventMouseButton { Pressed: true } button)
        {
            if (button.ButtonIndex == MouseButton.Right)
                TreeActionAt(button.Position, button.ShiftPressed);
            if (button.ButtonIndex == MouseButton.WheelUp)
                Zoom(button.Position, 1.25f);
            if (button.ButtonIndex == MouseButton.WheelDown)
                Zoom(button.Position, 0.8f);
        }
        if (@event is not InputEventMouseMotion motion)
            return;
        if (motion.ButtonMask.HasFlag(MouseButtonMask.Left))
            Pan(Position + motion.Relative * Scale);
        InspectAt(motion.Position);
    }

    public void TreeActionAt(Vector2 position, bool reload)
    {
        if (entities?.EditTree != null && IndexAt(position) is int index)
            TreeRequested?.Invoke(index, reload);
    }

    public void InspectAt(Vector2 position)
    {
        if (map != null && IndexAt(position) is int index)
            Inspected?.Invoke(entities?.Inspect(index) ?? map.Inspect(index));
    }

    private int? IndexAt(Vector2 position)
    {
        if (map == null || preview.Visible)
            return null;
        float side = Math.Min(Size.X, Size.Y);
        var tile = (position - (Size - Vector2.One * side) / 2) * map.Request.Side / side;
        if (tile.X < 0 || tile.Y < 0 || tile.X >= map.Request.Side || tile.Y >= map.Request.Side)
            return null;
        return (int)tile.Y * map.Request.Side + (int)tile.X;
    }

    internal void FocusTile(int index)
    {
        if (map == null || preview.Visible)
            return;
        int length = map.Request.Side;
        float side = Math.Min(Size.X, Size.Y);
        var center = new Vector2(index % length + 0.5f, index / length + 0.5f);
        var point = (Size - Vector2.One * side) / 2 + center * side / length;
        Scale = Vector2.One * MaximumZoom;
        Pan(Size / 2 - point * Scale);
        ZoomChanged?.Invoke(Scale.X);
        InspectAt(point);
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
        Scale = Vector2.One * Math.Clamp(Scale.X * factor, 1, MaximumZoom);
        Pan(Position + focus * (before - Scale));
        ZoomChanged?.Invoke(Scale.X);
    }

    private void Pan(Vector2 target) => Position = target.Clamp(Size - Size * Scale, Vector2.Zero);
}
