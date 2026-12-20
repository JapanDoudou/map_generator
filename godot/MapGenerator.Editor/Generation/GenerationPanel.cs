using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;

namespace MapGenerator.Editor.Generation;

public partial class GenerationPanel : HBoxContainer
{
    [Export] public Gradient RegionColors { get; set; } = null!;
    public IMapGenerator Generator { get; set; } = null!;
    private MapSettings settings = null!;
    private MapView view = null!;
    private Label status = null!;
    private Button generate = null!;
    private Button cancel = null!;
    private Button altitude = null!;
    private Button network = null!;
    private Button regions = null!;
    private CancellationTokenSource? cancellation;
    private Task<MapLayers>? pending;
    private MapLayers? layers;
    private OptionButton display = null!;
    private Button compare = null!;
    private Label legend = null!;
    private MapFrame? previous;

    public override void _Ready()
    {
        settings = GetNode<MapSettings>("%Settings");
        view = GetNode<MapView>("%MapView");
        status = GetNode<Label>("%Status");
        generate = GetNode<Button>("%Generate");
        cancel = GetNode<Button>("%Cancel");
        altitude = GetNode<Button>("%Altitude");
        network = GetNode<Button>("%Network");
        network.Toggled += Switch;
        regions = GetNode<Button>("%Regions");
        display = settings.GetNode<OptionButton>("%ClimateView");
        compare = settings.GetNode<Button>("%PreviousClimate");
        legend = settings.GetNode<Label>("%ClimateLegend");
        display.ItemSelected += SelectClimate;
        compare.Toggled += Compare;
        generate.Pressed += Start;
        cancel.Pressed += Cancel;
        view.Inspected += Inspect;
        view.ZoomChanged += ShowZoom;
        altitude.Toggled += Switch;
        regions.Toggled += Switch;
        GetNode<Button>("%Relief").Toggled += Switch;
        Start();
    }

    private void Start()
    {
        if (pending != null)
            return;
        MapRequest request;
        try
        { request = settings.Read(); }
        catch (FormatException error)
        {
            status.Text = error.Message;
            return;
        }
        var palette = RegionColors.Colors.Select(c => c.ToRgba32()).ToArray();
        cancellation = new();
        var token = cancellation.Token;
        var generator = Generator;
        pending = Task.Run(() => MapLayers.Create(generator.Generate(request, token), palette, token), token);
        Busy(true);
        status.Text = $"Génération de {request.Side} × {request.Side} tuiles…";
    }

    private void Cancel() => cancellation?.Cancel();

    private void Busy(bool busy)
    {
        generate.Disabled = busy;
        generate.Visible = !busy;
        cancel.Visible = busy;
    }

    public override void _Process(double delta)
    {
        if (pending is not { IsCompleted: true } work)
            return;
        pending = null;
        using var owner = cancellation!;
        cancellation = null;
        Busy(false);
        if (work.Exception?.GetBaseException() is Exception error)
        {
            status.Text = error switch
            {
                ArgumentException { ParamName: nameof(WaterRequest.WaterfallPercent) } => "Seuil des cascades trop bas pour les rapides.",
                ArgumentException { ParamName: "connections" or "settlements" } => error.Message.Split(" (", 2)[0],
                ArgumentException { ParamName: "biomes" } =>
                    layers == null ? "Biomes impossibles. Réduisez le nombre ou la surface."
                        : "Biomes impossibles. Carte précédente conservée. Réduisez le nombre ou la surface.",
                ArgumentException => "Carte impossible. Réduisez la surface ou l’espacement.",
                _ => "Échec de la génération. Consultez le journal."
            };
            if (error is not ArgumentException)
                GD.PushError(error.ToString());
            return;
        }
        if (owner.IsCancellationRequested || work.IsCanceled)
        {
            status.Text = "Génération annulée";
            return;
        }
        var next = work.GetAwaiter().GetResult();
        previous = null;
        if (layers?.Frame is { Views: not null } old && old.Request.SameTerrain(next.Frame.Request))
        {
            // Share the new terrain arrays. Keep only the previous climate for comparison.
            previous = next.Frame with { Request = old.Request, Views = old.Views, Climate = old.Climate };
        }
        layers = next;
        network.Disabled = next.Frame.Network == null;
        if (network.Disabled && network.ButtonPressed)
            GetNode<Button>("%Relief").ButtonPressed = true;
        settings.GetNode<Label>("%ConnectionSummary").Text = next.Frame.ConnectionSummary ?? string.Empty;
        compare.SetPressedNoSignal(false);
        display.Disabled = next.Frame.Views == null;
        var request = layers.Frame.Request;
        string places = request.Continents == 1 ? "1 continent" : $"{request.Continents} continents";
        status.Text = $"{places}   ·   {request.Side} × {request.Side}   ·   Graine {request.Seed}";
        Inspect("Survolez la carte pour explorer le terrain");
        if (display.Selected > 0 && !display.Disabled)
            SelectClimate(display.Selected);
        else
            Switch(true);
    }

    private void SelectClimate(long index)
    {
        if (layers?.Frame.Views == null || index == 0)
        {
            GetNode<Button>("%Relief").ButtonPressed = true;
            return;
        }
        GetNode<Control>("%NetworkKey").Visible = false;
        altitude.ButtonGroup.GetPressedButton()?.SetPressedNoSignal(false);
        compare.Disabled = previous == null;
        Compare(compare.ButtonPressed);
    }

    private void Compare(bool active)
    {
        var frame = active ? previous : layers?.Frame;
        if (frame?.Views is not { } views || display.Selected == 0)
            return;
        var (colors, scale) = display.Selected switch
        {
            1 => (views.Temperature, "Bleu  −25 °C    ·    Rouge  40 °C"),
            2 => (views.Humidity, "Ocre  0 %    ·    Bleu  100 %"),
            4 => (views.Biomes, BiomeLegend(frame.Request.Biomes, views.BiomeCount)),
            _ => (views.Forest, "Sable  0 %    ·    Vert  100 %")
        };
        var models = settings.GetNode<OptionButton>("%Model");
        string model = models.GetItemText(frame.Request.Climate?.Model ?? models.Selected);
        legend.Text = $"{model}\n{scale}";
        legend.Visible = true;
        compare.Text = active ? "Revenir au climat actuel" : "Voir le climat précédent";
        Inspect($"Climat · {model}  ·  Survolez la carte pour lire les valeurs");
        view.ShowMap(frame, colors);
    }

    private static string BiomeLegend(BiomeRequest? request, int count)
    {
        if (request == null)
            return $"{count} biomes";
        string nuclei = request.Regions == 1 ? "1 noyau" : $"{request.Regions} noyaux";
        return $"{count} biomes  ·  {nuclei} de Voronoï";
    }

    private void Switch(bool active)
    {
        if (!active || layers == null)
            return;
        display.Select(0);
        legend.Visible = false;
        compare.SetPressedNoSignal(false);
        compare.Disabled = true;
        compare.Text = "Voir le climat précédent";
        Inspect("Survolez la carte pour explorer le terrain");
        var colors = layers.Frame.Colors;
        if (altitude.ButtonPressed)
            colors = layers.Altitude;
        if (regions.ButtonPressed)
            colors = layers.Regions;
        GetNode<Control>("%NetworkKey").Visible = network.ButtonPressed;
        if (network.ButtonPressed && layers.Frame.Network is { } overlay)
        {
            colors = overlay.Colors;
            GetNode<Label>("%NetworkLegend").Text = NetworkLegend(overlay);
        }
        view.ShowMap(layers.Frame, colors);
    }

    private static string NetworkLegend(NetworkView overlay)
    {
        string bridges = overlay.BridgeCount == 1 ? "1 pont" : $"{overlay.BridgeCount} ponts";
        if (overlay.CityCount > 0)
        {
            string cities = overlay.CityCount == 1 ? "1 ville" : $"{overlay.CityCount} villes";
            string villages = overlay.VillageCount == 1 ? "1 village" : $"{overlay.VillageCount} villages";
            return $"{cities} · {villages} · {bridges}\nCorail · Villes     Menthe · Villages     Or · Ponts";
        }
        if (overlay.BridgeCount == 0)
            return "Aucun pont · Activez les connexions ou les villes";
        return $"{bridges} · Or et blanc · Accès sur chaque rive";
    }

    private void ShowZoom(float zoom) => GetNode<Button>("%Reset").Text = $"{zoom * 100:0} %";
    private void Inspect(string text) => GetNode<Label>("%Inspect").Text = text;

    public override void _ExitTree()
    {
        display.ItemSelected -= SelectClimate;
        compare.Toggled -= Compare;
        generate.Pressed -= Start;
        cancel.Pressed -= Cancel;
        view.Inspected -= Inspect;
        view.ZoomChanged -= ShowZoom;
        altitude.Toggled -= Switch;
        regions.Toggled -= Switch;
        network.Toggled -= Switch;
        GetNode<Button>("%Relief").Toggled -= Switch;
        if (pending == null)
            return;
        var owner = cancellation!;
        owner.Cancel();
        _ = pending.ContinueWith(task =>
        {
            if (task.Exception != null)
                Console.Error.WriteLine(task.Exception);
            owner.Dispose();
        }, TaskScheduler.Default);
        pending = null;
        cancellation = null;
    }
}
