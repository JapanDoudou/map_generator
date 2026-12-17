using System;
using Godot;
using MapGenerator.Core;

namespace MapGenerator.Editor;

public partial class MapCanvas : Control
{
    private ImageTexture? texture;
    private Vector2 offset;
    private float scale;
    private Vector2I selected = new(256, 80);
    public Vector2I Selected => selected;
    public event Action? Changed;

    public override void _Ready()
    {
        ClipContents = true;
        TextureFilter = TextureFilterEnum.Nearest;
        MouseDefaultCursorShape = CursorShape.Cross;
        GuiInput += Navigate;
    }

    public void ShowLayer(SampleMap map, PreviewLayer layer)
    {
        var grid = map.Terrain.Grid;
        var pixels = new byte[grid.Count * 3];
        int i = 0;
        for (int y = 0; y < grid.Height; y++)
        for (int x = 0; x < grid.Width; x++)
        {
            int color = SamplePalette.Color(map, x, y, layer);
            pixels[i++] = (byte)(color >> 16);
            pixels[i++] = (byte)(color >> 8);
            pixels[i++] = (byte)color;
        }
        using var image = Image.CreateFromData(grid.Width, grid.Height, false, Image.Format.Rgb8, pixels);
        texture?.Dispose();
        texture = ImageTexture.CreateFromImage(image);
        if (scale == 0) ResetView();
        QueueRedraw();
    }

    public void ResetView()
    {
        if (texture == null) return;
        offset = Vector2.Zero;
        scale = Size.X / texture.GetWidth();
        QueueRedraw();
    }

    private void Navigate(InputEvent input)
    {
        if (texture == null) return;
        if (input is InputEventMouseMotion motion && motion.ButtonMask.HasFlag(MouseButtonMask.Left))
            offset += motion.Relative;
        else if (input is InputEventMouseButton { Pressed: true } button)
        {
            Vector2 tile = (button.Position - offset) / scale;
            if (button.ButtonIndex == MouseButton.Left)
            {
                if (!new Rect2(Vector2.Zero, texture.GetSize()).HasPoint(tile)) return;
                selected = (Vector2I)tile.Floor();
                Changed?.Invoke();
            }
            else if (button.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
            {
                float factor = button.ButtonIndex == MouseButton.WheelUp ? 1.5f : 1 / 1.5f;
                scale = Mathf.Clamp(scale * factor, Size.X / texture.GetWidth(), 32f);
                offset = button.Position - tile * scale;
            }
        }
        offset = offset.Clamp(Size - texture.GetSize() * scale, Vector2.Zero);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (texture == null) return;
        DrawTextureRect(texture, new Rect2(offset, texture.GetSize() * scale), false);
        Vector2 center = offset + ((Vector2)selected + Vector2.One * 0.5f) * scale;
        DrawArc(center, 10, 0, Mathf.Tau, 48, Colors.Black, 5, true);
        DrawArc(center, 10, 0, Mathf.Tau, 48, Colors.White, 2.5f, true);
        DrawCircle(center, 2, Colors.White);
    }

    public override void _ExitTree()
    {
        GuiInput -= Navigate;
        texture?.Dispose();
    }
}
