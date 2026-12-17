using System;
using Godot;
using MapGenerator.Core;

namespace MapGenerator.Editor;

public partial class MapCanvas : Control
{
    private PlacementStudy? placement;
    private ImageTexture? texture;
    private Vector2 offset;
    private float scale;
    private Vector2I selected;
    public Vector2I Selected => selected;
    public event Action? Changed;

    public override void _Ready()
    {
        ClipContents = true;
        TextureFilter = TextureFilterEnum.Nearest;
        MouseDefaultCursorShape = CursorShape.Cross;
        GuiInput += Navigate;
    }

    public void ShowLayer(SampleMap map, PreviewLayer layer, PlacementStudy study, SampleRoad road)
    {
        placement = layer == PreviewLayer.Placement ? study : null;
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
        if (layer == PreviewLayer.Composite)
        {
            foreach (var point in road.Cells)
            {
                int index = (point.Y*grid.Width+point.X)*3;
                bool bridge = (Ground)map.Terrain[point.X,point.Y] == Ground.River;
                pixels[index] = 255;
                pixels[index+1] = bridge ? (byte)99 : (byte)224;
                pixels[index+2] = bridge ? (byte)68 : (byte)130;
            }
        }
        using var image = Image.CreateFromData(grid.Width, grid.Height, false, Image.Format.Rgb8, pixels);
        texture?.Dispose();
        texture = ImageTexture.CreateFromImage(image);
        if (scale == 0)
        {
            if (road.Path.Crossings.Count > 0)
            {
                var bridge = road.Path.Crossings[0];
                selected = new((bridge.Start.X+bridge.End.X)/2,(bridge.Start.Y+bridge.End.Y)/2);
            }
            ResetView();
        }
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
        if (placement != null) DrawPlacement(placement);
        Vector2 center = offset + ((Vector2)selected + Vector2.One * 0.5f) * scale;
        DrawArc(center, 10, 0, Mathf.Tau, 48, Colors.Black, 5, true);
        DrawArc(center, 10, 0, Mathf.Tau, 48, Colors.White, 2.5f, true);
        DrawCircle(center, 2, Colors.White);
    }

    private Rect2 Bounds(TileArea area) =>
        new(offset + new Vector2(area.X,area.Y) * scale, new Vector2(area.Width,area.Height) * scale);

    private void DrawPlacement(PlacementStudy study)
    {
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("10222b48"));
        foreach (var site in study.Sites)
        {
            var rect = Bounds(site.Area);
            bool city = site.Kind == SettlementKind.City;
            DrawRect(rect, new Color(city ? "123647eb" : "623e38eb"));
            DrawRect(rect, new Color(city ? "85ffda" : "ffbc88"), false, 2);
            DrawString(ThemeDB.FallbackFont, rect.Position + new Vector2(0,rect.Size.Y/2 + 5),
                city ? $"V{site.Number}" : "v", HorizontalAlignment.Center, rect.Size.X, 14);
            foreach (var gate in site.Gates)
            {
                var point = offset + new Vector2(gate.X+0.5f,gate.Y+0.5f) * scale;
                var direction = gate.Direction switch
                {
                    Heading.North => Vector2.Up, Heading.South => Vector2.Down,
                    Heading.East => Vector2.Right, _ => Vector2.Left
                };
                DrawLine(point, point + direction * 8, new Color("ffdb67"), 3);
                DrawCircle(point, 4, new Color("ffdb67"));
            }
        }
        var inspection = study.Inspect(selected.X,selected.Y);
        if (inspection.Site != null) return;
        var color = new Color(inspection.Issue == SiteIssue.None ? "92ffd2" : "ff6469");
        DrawRect(Bounds(inspection.Area), new Color(color, 0.3f));
        DrawRect(Bounds(inspection.Area), color, false, 3);
    }

    public override void _ExitTree()
    {
        GuiInput -= Navigate;
        texture?.Dispose();
    }
}
