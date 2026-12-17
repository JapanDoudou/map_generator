using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MapGenerator.Core;

namespace MapGenerator.Editor;

public partial class Main : Label
{
    private readonly Dictionary<PreviewLayer, Button> layers = new();
    private readonly MapCanvas canvas = new();
    private Label coordinates = null!;
    private Label value = null!;
    private Label detail = null!;
    private PreviewLayer layer;
    private SampleMap? map;
    private Task<SampleMap>? pending;

    public override void _Ready()
    {
        Text = ProductInfo.Name;
        Position = new Vector2(32, 19);
        AddThemeFontSizeOverride("font_size", 28);
        AddLabel("Subtitle", "CARTE TÉMOIN    /    512 × 512", 395, 13, 14, "93b7b9");
        Place(canvas, "MapView", 0, 61, 640, 640);
        canvas.Changed += Inspect;
        AddLabel("Help", "Molette  ·  Zoom       Glisser  ·  Déplacer       Clic  ·  Inspecter", 0, 710, 14, "a9bfc4");

        AddLabel("Layers", "COUCHES", 680, 61, 14, "81ddbb");
        AddLayer(PreviewLayer.Composite, "Vue d’ensemble");
        AddLayer(PreviewLayer.Elevation, "Altitude");
        AddLayer(PreviewLayer.Terrain, "Terrain");
        AddLayer(PreviewLayer.Sites, "Villes et village");
        AddButton("Reset", "Recentrer", 884, 0, 172, canvas.ResetView);
        AddLabel("Inspector", "TUILE SÉLECTIONNÉE", 680, 355, 14, "81ddbb");
        coordinates = AddLabel("Coordinates", "", 680, 389, 18, "aec1c5");
        value = AddLabel("Value", "", 680, 425, 28, "ffffff");
        detail = AddLabel("Detail", "", 680, 476, 16, "aec1c5");
        pending = Task.Run(() => SampleMap.Create());
    }

    private void Place(Control child, string name, int x, int y, int width, int height)
    {
        child.Name = name;
        child.Position = new Vector2(x, y);
        child.Size = new Vector2(width, height);
        AddChild(child);
    }

    private Label AddLabel(string name, string text, int x, int y, int size, string color)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", new Color(color));
        Place(label, name, x, y, 0, 0);
        return label;
    }

    private Button AddButton(string name, string text, int x, int y, int width, Action action)
    {
        var button = new Button { Text = text };
        foreach (var (state, color) in new[] { ("normal","213641"), ("hover","335362"), ("pressed","196b5b") })
        {
            var style = new StyleBoxFlat { BgColor = new Color(color) };
            style.SetCornerRadiusAll(8);
            button.AddThemeStyleboxOverride(state, style);
        }
        button.Pressed += action;
        Place(button, name, x, y, width, 46);
        return button;
    }

    private void AddLayer(PreviewLayer mode, string title)
    {
        var button = AddButton(mode.ToString(), title, 680, 100 + 55 * layers.Count, 376, () => Select(mode));
        button.ToggleMode = true;
        layers.Add(mode, button);
    }

    public override void _Process(double delta)
    {
        if (pending is not { IsCompleted: true }) return;
        var completed = pending;
        pending = null;
        map = completed.GetAwaiter().GetResult();
        Select(layer);
    }

    private void Select(PreviewLayer mode)
    {
        layer = mode;
        foreach (var entry in layers)
            entry.Value.SetPressedNoSignal(entry.Key == mode);
        if (map == null) return;
        canvas.ShowLayer(map, mode);
        Inspect();
    }

    private void Inspect()
    {
        if (map == null) return;
        int x = canvas.Selected.X, y = canvas.Selected.Y;
        string terrain = (Ground)map.Terrain[x,y] switch
        {
            Ground.River => "Rivière", Ground.Sea => "Mer", Ground.Ridge => "Crête", _ => "Plaine"
        };
        string site = map.Occupation[x,y] switch
        {
            0 => "Hors localité", 4 => "Village", var id => $"Ville {id}"
        };
        string altitude = $"{map.Elevation[x,y]} m";
        coordinates.Text = $"X {x}   Y {y}";
        value.Text = layer switch
        {
            PreviewLayer.Elevation => altitude,
            PreviewLayer.Sites => site,
            _ => terrain
        };
        detail.Text = layer == PreviewLayer.Elevation ? $"{terrain}   ·   {site}" :
            layer == PreviewLayer.Sites ? $"{terrain}   ·   {altitude}" : $"{altitude}   ·   {site}";
    }
}
