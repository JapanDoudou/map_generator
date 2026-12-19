using System;
using System.Linq;
using System.Collections.Generic;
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
    private PreviewLayer layer = PreviewLayer.Composite;
    private Label roadSummary = null!;
    private SampleNetwork? network;
    private Label costs = null!;
    private Button candidates = null!;
    private bool showCandidates = true;
    private PlacementStudy? study;
    private SampleMap? map;
    private MapCalculation? pending;
    private Button generate = null!;
    private Button cancel = null!;
    private Label status = null!;
    private Label revision = null!;
    private int version;
    private readonly ProgressBar progress = new() { ShowPercentage = false };

    public override void _Ready()
    {
        Text = ProductInfo.Name;
        Position = new Vector2(32, 19);
        AddThemeFontSizeOverride("font_size", 28);
        AddLabel("Subtitle", "CARTE TÉMOIN    /    512 × 512", 395, 13, 14, "93b7b9");
        Place(canvas, "MapView", 0, 61, 640, 640);
        canvas.Changed += Inspect;
        AddLabel("Help", "Molette  ·  Zoom       Glisser  ·  Déplacer       Clic  ·  Inspecter", 0, 710, 14, "a9bfc4");

        roadSummary = AddLabel("RoadSummary", "", 680, 512, 16, "ffda89");
        AddLabel("Layers", "COUCHES", 680, 61, 14, "81ddbb");
        AddLayer(PreviewLayer.Composite, "Vue d’ensemble");
        AddLayer(PreviewLayer.Elevation, "Altitude");
        AddLayer(PreviewLayer.Terrain, "Terrain");
        AddLayer(PreviewLayer.Sites, "Localités");
        AddLayer(PreviewLayer.Placement, "Placement");
        candidates = AddButton("Candidates", "Masquer les variantes", 872, 191, 184, () =>
        {
            showCandidates = !showCandidates;
            Select(layer);
        });
        costs = AddLabel("Costs", "", 680, 249, 16, "ffda89");
        AddButton("Reset", "Recentrer", 884, 0, 172, canvas.ResetView);
        AddLabel("Inspector", "TUILE SÉLECTIONNÉE", 680, 355, 14, "81ddbb");
        coordinates = AddLabel("Coordinates", "", 680, 389, 18, "aec1c5");
        value = AddLabel("Value", "", 680, 425, 28, "ffffff");
        detail = AddLabel("Detail", "", 680, 476, 16, "aec1c5");
        status = AddLabel("Status", "", 680, 556, 16, "81ddbb");
        revision = AddLabel("Revision", "", 956, 556, 15, "aec1c5");
        var fill = new StyleBoxFlat { BgColor = new Color("81ddbb") };
        fill.SetCornerRadiusAll(5);
        progress.AddThemeStyleboxOverride("fill", fill);
        Place(progress, "Progress", 680, 596, 376, 10);
        generate = AddButton("Generate", "Recalculer", 680, 638, 208, StartCalculation);
        cancel = AddButton("Cancel", "Annuler", 900, 638, 156, () => pending?.Cancel());
        StartCalculation();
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
        var button = AddButton(mode.ToString(), title, 680 + layers.Count%2*192, 91 + 50*(layers.Count/2), 184, () => Select(mode));
        button.ToggleMode = true;
        layers.Add(mode, button);
    }

    private void StartCalculation()
    {
        if (pending != null) return;
        generate.Disabled = true;
        cancel.Disabled = false;
        progress.Value = 0;
        status.Text = "Calcul en cours";
        pending = new MapCalculation();
    }

    public override void _Process(double delta)
    {
        if (pending == null) return;
        progress.Value = pending.Percent;
        if (!pending.Result.IsCompleted)
        {
            status.Text = $"Calcul en cours · {progress.Value} %";
            return;
        }

        using var completed = pending;
        pending = null;
        generate.Disabled = false;
        cancel.Disabled = true;
        if (completed.Result.IsFaulted)
        {
            GD.PushError(completed.Result.Exception!.ToString());
            status.Text = "Échec du calcul";
            progress.Value = 0;
            return;
        }
        if (completed.Cancelled || completed.Result.IsCanceled)
        {
            status.Text = "Calcul annulé";
            progress.Value = 0;
            return;
        }
        (map, study, network) = completed.Result.GetAwaiter().GetResult();
        SetMeta("graph",network.GraphJson);
        costs.Text = string.Join("\n",network.Plan.Candidates.Select(pair =>
        {
            string choice = network.Plan.Forest.Links.Contains(pair) ? "retenue" : "variante";
            string cost = pair.Route == null ? "inaccessible" : $"{pair.Route.Cost:F1}   ·   {choice}";
            return $"V{pair.A+1} – V{pair.B+1}      {cost}";
        }));
        Select(layer);
        revision.Text = $"Carte n° {++version}";
        progress.Value = 100;
        status.Text = "Carte prête · 100 %";
    }

    public override void _ExitTree()
    {
        canvas.Changed -= Inspect;
        pending?.Dispose();
        pending = null;
    }

    private void Select(PreviewLayer mode)
    {
        layer = mode;
        foreach (var entry in layers)
            entry.Value.SetPressedNoSignal(entry.Key == mode);
        if (map == null) return;
        var graph = network!;
        roadSummary.Visible = mode is PreviewLayer.Composite or PreviewLayer.Placement;
        candidates.Text = showCandidates ? "Masquer la variante" : "Voir la variante";
        candidates.Disabled = !roadSummary.Visible;
        costs.Visible = roadSummary.Visible;
        GetNode<Label>("Help").Text = mode==PreviewLayer.Placement
            ? "Portes jaunes · utilisées     Portes blanches · disponibles     Clic · Inspecter"
            : "Molette  ·  Zoom       Glisser  ·  Déplacer       Clic  ·  Inspecter";
        int bridges = graph.Lines.Sum(line=>line.Path.Crossings.Count);
        roadSummary.Text = $"{graph.Lines[0].Width} tuiles  ·  {bridges} pont  ·  Usure {SampleNetwork.Percent} % ({graph.Wear.Changed.Count}/{graph.Wear.Total})";
        canvas.ShowLayer(map,mode,study!,graph,showCandidates);
        Inspect();
    }

    private void Inspect()
    {
        if (map == null) return;
        int x = canvas.Selected.X, y = canvas.Selected.Y;
        coordinates.Text = $"X {x}   Y {y}";
        string terrain = (Ground)map.Terrain[x,y] switch
        {
            Ground.River => "Rivière", Ground.Sea => "Mer", Ground.Ridge => "Crête", _ => "Plaine"
        };
        if ((layer is PreviewLayer.Composite or PreviewLayer.Placement) && network!.Cells.TryGetValue(new(x,y),out var kind))
        {
            value.Text = network.Gates.Contains(new(x,y)) ? "Porte" :
                map.Occupation[x,y]!=0 ? "Rue" :
                (Ground)map.Terrain[x,y] == Ground.River ? "Pont" :
                network.Wear.Changed.Contains(new(x,y)) ? "Sentier usé" :
                kind == RoadKind.Track ? "Chemin" : "Route";
            detail.Text = $"{terrain}   ·   {map.Elevation[x,y]} m";
            return;
        }
        if (layer == PreviewLayer.Placement)
        {
            ShowPlacement(study!.Inspect(x,y));
            return;
        }
        int id = map.Occupation[x,y];
        var settlement = id==0 ? null : study!.Sites[id-1];
        string site = settlement == null ? "Hors localité" :
            settlement.Kind==SettlementKind.Village ? "Village" : $"Ville {settlement.Number}";
        string altitude = $"{map.Elevation[x,y]} m";
        value.Text = layer switch
        {
            PreviewLayer.Elevation => altitude,
            PreviewLayer.Sites => site,
            _ => terrain
        };
        detail.Text = layer == PreviewLayer.Elevation ? $"{terrain}   ·   {site}" :
            layer == PreviewLayer.Sites ? $"{terrain}   ·   {altitude}" : $"{altitude}   ·   {site}";
    }

    private void ShowPlacement(SiteInspection inspection)
    {
        if (inspection.Site is { } site)
        {
            value.Text = site.Kind == SettlementKind.City ? $"Ville {site.Number}" : "Village";
            detail.Text = $"{site.Area.Width} × {site.Area.Height}   ·   Score {site.Score}\nJaune · utilisé     Blanc · disponible";
            return;
        }
        value.Text = inspection.Issue switch
        {
            SiteIssue.None => "Site libre",
            SiteIssue.Outside => "Bord de carte",
            SiteIssue.Water => "Eau",
            SiteIssue.Ridge => "Crête",
            SiteIssue.Slope => "Pente excessive",
            SiteIssue.Reserved => "Trop proche",
            SiteIssue.NoAccess => "Aucune sortie",
            _ => throw new ArgumentOutOfRangeException(nameof(inspection))
        };
        string verdict = inspection.Issue == SiteIssue.None ? $"{inspection.GateCount} accès" : "Refusé";
        detail.Text = $"Ville {inspection.Area.Width} × {inspection.Area.Height}   ·   {verdict}\nCliquez sur une porte ou une voie";
    }
}
