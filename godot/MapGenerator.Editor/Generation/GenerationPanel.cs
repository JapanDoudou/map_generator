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
    private Button regions = null!;
    private CancellationTokenSource? cancellation;
    private Task<MapLayers>? pending;
    private MapLayers? layers;

    public override void _Ready()
    {
        settings = GetNode<MapSettings>("%Settings");
        view = GetNode<MapView>("%MapView");
        status = GetNode<Label>("%Status");
        generate = GetNode<Button>("%Generate");
        cancel = GetNode<Button>("%Cancel");
        altitude = GetNode<Button>("%Altitude");
        regions = GetNode<Button>("%Regions");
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
        layers = work.GetAwaiter().GetResult();
        var request = layers.Frame.Request;
        string places = request.Continents == 1 ? "1 continent" : $"{request.Continents} continents";
        status.Text = $"{places}   ·   {request.Side} × {request.Side}   ·   Graine {request.Seed}";
        Inspect("Survolez la carte pour explorer le terrain");
        Switch(true);
    }

    private void Switch(bool active)
    {
        if (!active || layers == null)
            return;
        var colors = layers.Frame.Colors;
        if (altitude.ButtonPressed)
            colors = layers.Altitude;
        if (regions.ButtonPressed)
            colors = layers.Regions;
        view.ShowMap(layers.Frame, colors);
    }

    private void ShowZoom(float zoom) => GetNode<Button>("%Reset").Text = $"{zoom * 100:0} %";
    private void Inspect(string text) => GetNode<Label>("%Inspect").Text = text;

    public override void _ExitTree()
    {
        generate.Pressed -= Start;
        cancel.Pressed -= Cancel;
        view.Inspected -= Inspect;
        view.ZoomChanged -= ShowZoom;
        altitude.Toggled -= Switch;
        regions.Toggled -= Switch;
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
