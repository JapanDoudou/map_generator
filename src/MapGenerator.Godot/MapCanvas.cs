using System;
using System.Linq;
using Godot;
using MapGenerator.Core;

namespace MapGenerator.Editor;

public partial class MapCanvas : Control
{
    private readonly Label[] labels = new Label[SampleMap.Sites.Count];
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
        for (int i=0; i<labels.Length; i++)
        {
            string name = i==3 ? "Village" : $"V{i+1}";
            var label = new Label { Name=name, Text=name, Visible=false, MouseFilter=MouseFilterEnum.Ignore };
            label.AddThemeColorOverride("font_outline_color",new Color("122932"));
            label.AddThemeConstantOverride("outline_size",6);
            labels[i] = label;
            AddChild(label);
        }
    }

    public void ShowLayer(SampleMap map, PreviewLayer layer, PlacementStudy study, SampleNetwork network, bool showCandidates)
    {
        foreach (var label in labels) label.Visible = layer==PreviewLayer.Composite;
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
            if (showCandidates)
            {
                foreach (var pair in network.Plan.Candidates.Except(network.Plan.Forest.Links))
                {
                    if (pair.Route==null) continue;
                    int step = 0;
                    foreach (var point in pair.Route.Path.Axis)
                        if (step++ % 8 < 5) Paint(point,0xffe6fa);
                }
            }
            foreach (var (point,kind) in network.Cells)
            {
                bool bridge = (Ground)map.Terrain[point.X,point.Y] == Ground.River;
                Paint(point,network.Gates.Contains(point) ? 0xffc04b :
                    map.Occupation[point.X,point.Y]!=0 ? 0xe7a654 : bridge ? 0xff6344 : network.Wear.Changed.Contains(point) ? 0xb47c47 :
                    kind==RoadKind.Track ? 0xfff3cf : 0xffdf75);
            }
        }

        void Paint(RoadPoint point,int color)
        {
            int index = (point.Y*grid.Width+point.X)*3;
            pixels[index] = (byte)(color>>16);
            pixels[index+1] = (byte)(color>>8);
            pixels[index+2] = (byte)color;
        }
        using var image = Image.CreateFromData(grid.Width, grid.Height, false, Image.Format.Rgb8, pixels);
        texture?.Dispose();
        texture = ImageTexture.CreateFromImage(image);
        if (scale == 0)
        {
            if (network.Lines.SelectMany(line=>line.Path.Crossings).FirstOrDefault() is { } bridge)
            {
                selected = new((bridge.Start.X+bridge.End.X)/2,(bridge.Start.Y+bridge.End.Y)/2);
            }
            ResetView();
        }
        UpdateView();
    }

    public void ResetView()
    {
        if (texture == null) return;
        offset = Vector2.Zero;
        scale = Size.X / texture.GetWidth();
        UpdateView();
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
        UpdateView();
    }

    private void UpdateView()
    {
        for (int i=0; i<labels.Length; i++)
        {
            var (x,y,size) = SampleMap.Sites[i];
            var label = labels[i];
            var top = offset + new Vector2(x,y-size/2)*scale;
            // North-facing gates need the space above their wall.
            label.Position = i>=2
                ? offset + new Vector2(x+size/2,y)*scale + new Vector2(6,-12)
                : top - new Vector2(label.GetMinimumSize().X/2,27);
        }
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
