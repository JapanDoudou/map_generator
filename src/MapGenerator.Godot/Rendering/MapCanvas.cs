using System;
using System.Linq;
using Godot;
using MapGenerator.Core;

namespace MapGenerator.Editor;

public partial class MapCanvas : Control
{
    private Label[] labels = [];
    private PlacementStudy? placement;
    private PlacementStudy? study;
    private SampleNetwork? network;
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

    private void CreateLabels(PlacementStudy layout)
    {
        foreach (var old in labels)
        {
            RemoveChild(old);
            old.QueueFree();
        }
        labels = new Label[layout.Sites.Count];
        for (int i = 0; i < labels.Length; i++)
        {
            var site = layout.Sites[i];
            string name = site.Kind == SettlementKind.Village ? "Village" : $"V{site.Number}";
            var label = new Label { Name = name, Text = name, Visible = false, MouseFilter = MouseFilterEnum.Ignore };
            label.AddThemeColorOverride("font_outline_color", new Color("122932"));
            label.AddThemeConstantOverride("outline_size", 6);
            labels[i] = label;
            AddChild(label);
        }
    }

    public void ShowLayer(SampleMap map, PreviewLayer layer, PlacementStudy study, SampleNetwork network, bool showCandidates)
    {
        if (labels.Length != study.Sites.Count)
            CreateLabels(study);
        this.study = study;
        this.network = network;
        bool roads = layer is PreviewLayer.Composite or PreviewLayer.Placement;
        foreach (var label in labels)
            label.Visible = roads;
        placement = layer == PreviewLayer.Placement ? study : null;
        var grid = map.Terrain.Grid;
        var pixels = new byte[grid.Count * 3];
        int i = 0;
        for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
            {
                int color = SamplePalette.Color(map, x, y, layer);
                if (placement != null)
                {
                    int id = map.Occupation[x, y];
                    if (id == 0)
                        color = (color >> 1 & 0x7f7f7f) + 0x10222b;
                    else
                        color = placement.Sites[id - 1].Kind == SettlementKind.City ? 0x123647 : 0x623e38;
                }
                pixels[i++] = (byte)(color >> 16);
                pixels[i++] = (byte)(color >> 8);
                pixels[i++] = (byte)color;
            }
        if (roads)
        {
            if (showCandidates)
            {
                foreach (var pair in network.Plan.Candidates.Except(network.Plan.Forest.Links))
                {
                    if (pair.Route == null)
                        continue;
                    int step = 0;
                    foreach (var point in pair.Route.Path.Axis)
                        if (step++ % 8 < 5)
                            Paint(point, 0xffe6fa);
                }
            }
            foreach (var (point, kind) in network.Cells)
            {
                Paint(point, RoadLegend.Describe(map, network, point, kind).Color);
            }
        }

        void Paint(RoadPoint point, int color)
        {
            int index = (point.Y * grid.Width + point.X) * 3;
            pixels[index] = (byte)(color >> 16);
            pixels[index + 1] = (byte)(color >> 8);
            pixels[index + 2] = (byte)color;
        }
        using var image = Image.CreateFromData(grid.Width, grid.Height, false, Image.Format.Rgb8, pixels);
        texture?.Dispose();
        texture = ImageTexture.CreateFromImage(image);
        if (scale == 0)
        {
            if (network.Lines.SelectMany(line => line.Path.Crossings).FirstOrDefault() is { } bridge)
            {
                selected = new((bridge.Start.X + bridge.End.X) / 2, (bridge.Start.Y + bridge.End.Y) / 2);
            }
            ResetView();
        }
        UpdateView();
    }

    public void ResetView()
    {
        if (texture == null)
            return;
        offset = Vector2.Zero;
        scale = Size.X / texture.GetWidth();
        UpdateView();
    }

    private void Navigate(InputEvent input)
    {
        if (texture == null)
            return;
        if (input is InputEventMouseMotion motion && motion.ButtonMask.HasFlag(MouseButtonMask.Left))
            offset += motion.Relative;
        else if (input is InputEventMouseButton { Pressed: true } button)
        {
            Vector2 tile = (button.Position - offset) / scale;
            if (button.ButtonIndex == MouseButton.Left)
            {
                if (!new Rect2(Vector2.Zero, texture.GetSize()).HasPoint(tile))
                    return;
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
        for (int i = 0; i < labels.Length; i++)
        {
            var a = study!.Sites[i].Area;
            int x = a.X + a.Width / 2, y = a.Y + a.Height / 2;
            var label = labels[i];
            float half = label.GetMinimumSize().X / 2;
            if (network!.Gates.Contains(new(x, a.Y)))
                label.Position = offset + new Vector2(x, a.Bottom) * scale + new Vector2(-half, 7);
            else if (study.Sites[i].Kind == SettlementKind.Village && !network.Gates.Contains(new(a.Right - 1, y)))
                label.Position = offset + new Vector2(a.Right, y) * scale + new Vector2(8, -12);
            else
                label.Position = offset + new Vector2(x, a.Y) * scale - new Vector2(half, 31);
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (texture == null)
            return;
        DrawTextureRect(texture, new Rect2(offset, texture.GetSize() * scale), false);
        if (placement != null)
            DrawPlacement(placement);
        Vector2 center = offset + ((Vector2)selected + Vector2.One * 0.5f) * scale;
        DrawArc(center, 10, 0, Mathf.Tau, 48, Colors.Black, 5, true);
        DrawArc(center, 10, 0, Mathf.Tau, 48, Colors.White, 2.5f, true);
        DrawCircle(center, 2, Colors.White);
    }

    private Rect2 Bounds(TileArea area) =>
        new(offset + new Vector2(area.X, area.Y) * scale, new Vector2(area.Width, area.Height) * scale);

    private void DrawPlacement(PlacementStudy study)
    {
        foreach (var site in study.Sites)
        {
            var rect = Bounds(site.Area);
            bool city = site.Kind == SettlementKind.City;
            DrawRect(rect, new Color(city ? "85ffda" : "ffbc88"), false, 1);
            foreach (var gate in site.Gates)
            {
                var point = offset + new Vector2(gate.X + 0.5f, gate.Y + 0.5f) * scale;
                var direction = gate.Direction switch
                {
                    Heading.North => Vector2.Up,
                    Heading.South => Vector2.Down,
                    Heading.East => Vector2.Right,
                    _ => Vector2.Left
                };
                bool used = network!.Gates.Contains(new(gate.X, gate.Y));
                var tint = new Color(used ? "ffdb67" : "edf7fa");
                DrawCircle(point, used ? 6 : 4, new Color("123647"));
                if (used)
                    DrawLine(point, point + direction * 8, tint, 3);
                DrawCircle(point, used ? 4 : 2, tint);
            }
        }
        if (network!.Cells.ContainsKey(new(selected.X, selected.Y)))
            return;
        var inspection = study.Inspect(selected.X, selected.Y);
        if (inspection.Site != null)
            return;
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
