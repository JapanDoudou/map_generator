using System;
using System.Linq;
using System.Collections.Generic;
using Godot;
using MapGenerator.Core;

namespace MapGenerator.Editor;

public partial class Main : Label
{
    private readonly Dictionary<PreviewLayer, Button> layers = new();
    private MapCanvas canvas = null!;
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
    private ProgressBar progress = null!;

    public override void _Ready()
    {
        canvas = GetNode<MapCanvas>("MapView");
        canvas.Changed += Inspect;
        coordinates = GetNode<Label>("Coordinates");
        value = GetNode<Label>("Value");
        detail = GetNode<Label>("Detail");
        roadSummary = GetNode<Label>("RoadSummary");
        costs = GetNode<Label>("Costs");
        status = GetNode<Label>("Status");
        revision = GetNode<Label>("Revision");
        progress = GetNode<ProgressBar>("Progress");
        candidates = GetNode<Button>("Candidates");
        candidates.Pressed += ToggleCandidates;
        generate = GetNode<Button>("Generate");
        generate.Pressed += StartCalculation;
        cancel = GetNode<Button>("Cancel");
        cancel.Pressed += () => pending?.Cancel();
        GetNode<Button>("Reset").Pressed += canvas.ResetView;
        foreach (var mode in Enum.GetValues<PreviewLayer>())
        {
            var button = GetNode<Button>(mode.ToString());
            button.Pressed += () => Select(mode);
            layers.Add(mode, button);
        }
        StartCalculation();
    }

    private void ToggleCandidates()
    {
        showCandidates = !showCandidates;
        Select(layer);
    }

    private void StartCalculation()
    {
        if (pending != null)
            return;
        generate.Disabled = true;
        cancel.Disabled = false;
        progress.Value = 0;
        status.Text = "Calcul en cours";
        pending = new MapCalculation();
    }

    public override void _Process(double delta)
    {
        if (pending == null)
            return;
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
        SetMeta("graph", network.GraphJson);
        costs.Text = string.Join("\n", network.Plan.Candidates.Select(pair =>
        {
            string choice = network.Plan.Forest.Links.Contains(pair) ? "retenue" : "variante";
            string cost = pair.Route == null ? "inaccessible" : $"{pair.Route.Cost:F1}   ·   {choice}";
            return $"V{pair.A + 1} – V{pair.B + 1}      {cost}";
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
        if (map == null)
            return;
        var graph = network!;
        roadSummary.Visible = mode is PreviewLayer.Composite or PreviewLayer.Placement;
        candidates.Text = showCandidates ? "Masquer la variante" : "Voir la variante";
        candidates.Disabled = !roadSummary.Visible;
        costs.Visible = roadSummary.Visible;
        GetNode<Label>("Help").Text = mode == PreviewLayer.Placement
            ? "Portes jaunes · utilisées     Portes blanches · disponibles     Clic · Inspecter"
            : "Molette  ·  Zoom       Glisser  ·  Déplacer       Clic  ·  Inspecter";
        int bridges = graph.Lines.Sum(line => line.Path.Crossings.Count);
        roadSummary.Text = $"{graph.Lines[0].Width} tuiles  ·  {bridges} pont  ·  Usure {SampleNetwork.Percent} % ({graph.Wear.Changed.Count}/{graph.Wear.Total})";
        canvas.ShowLayer(map, mode, study!, graph, showCandidates);
        Inspect();
    }

    private void Inspect()
    {
        if (map == null)
            return;
        int x = canvas.Selected.X, y = canvas.Selected.Y;
        coordinates.Text = $"X {x}   Y {y}";
        string terrain = (Ground)map.Terrain[x, y] switch
        {
            Ground.River => "Rivière",
            Ground.Sea => "Mer",
            Ground.Ridge => "Crête",
            _ => "Plaine"
        };
        if ((layer is PreviewLayer.Composite or PreviewLayer.Placement) && network!.Cells.TryGetValue(new(x, y), out var kind))
        {
            value.Text = RoadLegend.Describe(map, network, new(x, y), kind).Label;
            detail.Text = $"{terrain}   ·   {map.Elevation[x, y]} m";
            return;
        }
        if (layer == PreviewLayer.Placement)
        {
            ShowPlacement(study!.Inspect(x, y));
            return;
        }
        int id = map.Occupation[x, y];
        var settlement = id == 0 ? null : study!.Sites[id - 1];
        string site = settlement switch
        {
            null => "Hors localité",
            { Kind: SettlementKind.Village } => "Village",
            _ => $"Ville {settlement.Number}"
        };
        string altitude = $"{map.Elevation[x, y]} m";
        value.Text = layer switch
        {
            PreviewLayer.Elevation => altitude,
            PreviewLayer.Sites => site,
            _ => terrain
        };
        detail.Text = layer switch
        {
            PreviewLayer.Elevation => $"{terrain}   ·   {site}",
            PreviewLayer.Sites => $"{terrain}   ·   {altitude}",
            _ => $"{altitude}   ·   {site}"
        };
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
