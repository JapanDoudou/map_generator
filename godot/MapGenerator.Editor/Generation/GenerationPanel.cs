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
    public string TreeSaveDirectory { get; set; } = "user://trees";
    private bool editingTrees;
    private MapSettings settings = null!;
    private MapView view = null!;
    private Label status = null!;
    private Button generate = null!;
    private Button cancel = null!;
    private Button altitude = null!;
    private Button focusHouse = null!;
    private int nextHouse;
    private Button entities = null!;
    private Button network = null!;
    private Button regions = null!;
    private CancellationTokenSource? cancellation;
    private Task<MapLayers>? pending;
    private MapLayers? layers;
    private OptionButton display = null!;
    private Button compare = null!;
    private Label legend = null!;
    private MapFrame? previous;
    [Export] public double PreviewSeconds { get; set; }
    private Button live = null!;
    private Button play = null!;
    private Button pause = null!;
    private Button step = null!;
    private Label phase = null!;
    private Label history = null!;
    private ProgressBar progress = null!;
    private LiveSession? session;
    private PreviewStage? shown;
    private bool paused;
    private double remaining;
    private TimeSpan elapsed;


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
        entities = GetNode<Button>("%Entities");
        focusHouse = GetNode<Button>("%FocusHouse");
        focusHouse.Pressed += FocusHouse;
        entities.Toggled += Switch;
        regions = GetNode<Button>("%Regions");
        display = settings.GetNode<OptionButton>("%ClimateView");
        compare = settings.GetNode<Button>("%PreviousClimate");
        legend = settings.GetNode<Label>("%ClimateLegend");
        display.ItemSelected += SelectClimate;
        compare.Toggled += Compare;
        generate.Pressed += Start;
        cancel.Pressed += Cancel;
        view.TreeRequested += EditTree;
        view.Inspected += Inspect;
        view.ZoomChanged += ShowZoom;
        altitude.Toggled += Switch;
        regions.Toggled += Switch;
        GetNode<Button>("%Relief").Toggled += Switch;
        live = GetNode<Button>("%Live");
        play = GetNode<Button>("%Play");
        pause = GetNode<Button>("%Pause");
        step = GetNode<Button>("%Step");
        phase = GetNode<Label>("%Phase");
        history = GetNode<Label>("%History");
        progress = GetNode<ProgressBar>("%Progress");
        GetNode<Control>("%Debugger").Visible = Generator is ILiveMapGenerator;
        live.Toggled += ToggleLive;
        play.Pressed += Play;
        pause.Pressed += Pause;
        step.Pressed += Advance;
        Start();
    }

    private void EditTree(int index, bool reload)
    {
        if (pending != null || layers is not { } current || current.Frame.Entities?.EditTree is not { } edit)
            return;
        var directory = ProjectSettings.GlobalizePath(TreeSaveDirectory);
        cancellation = new();
        var token = cancellation.Token;
        editingTrees = true;
        pending = Task.Run(() =>
        {
            var updated = edit(index, reload, directory, token);
            if (updated == null)
                return current;
            return current with { Frame = current.Frame with { Entities = updated } };
        }, token);
        Busy(true);
        cancel.Visible = false;
    }

    private void FinishTreeEdit(Task<MapLayers> work)
    {
        editingTrees = false;
        if (work.Exception?.GetBaseException() is Exception error)
        {
            status.Text = $"Arbres · {error.Message}";
            return;
        }
        if (work.IsCanceled)
            return;
        var updated = work.GetAwaiter().GetResult();
        bool changed = !ReferenceEquals(updated, layers);
        layers = updated;
        if (entities.ButtonPressed && display.Selected == 0)
            Switch(true);
        status.Text = changed ? "Arbres · Sauvegarde synchronisée" : "Sélectionnez un arbre";
    }

    private void Start()
    {
        if (pending != null)
            return;
        MapRequest request;
        try
        {
            var args = OS.GetCmdlineUserArgs();
            string? Option(string prefix) =>
                args.FirstOrDefault(arg => arg.StartsWith(prefix, StringComparison.Ordinal))?[prefix.Length..];
            request = settings.Read() with
            {
                ProgressionFile = Option("--progression="),
                CampFile = Option("--camps="),
                ExplorationFile = Option("--exploration=")
            };
        }
        catch (FormatException error)
        {
            status.Text = error.Message;
            return;
        }
        var palette = RegionColors.Colors.Select(c => c.ToRgba32()).ToArray();
        cancellation = new();
        var token = cancellation.Token;
        var generator = Generator;
        var stream = BeginPreview(generator, token);
        pending = Task.Run(() =>
        {
            var frame = stream == null ? generator.Generate(request, token)
                : ((ILiveMapGenerator)generator).GenerateLive(request, stream.Publish, token);
            return MapLayers.Create(frame, palette, token);
        }, token);
        Busy(true);
        status.Text = $"Génération de {request.Side} × {request.Side} tuiles…";
    }

    private LiveSession? BeginPreview(IMapGenerator generator, CancellationToken token)
    {
        history.Text = string.Empty;
        progress.Value = 0;
        phase.Text = "Prêt pour la prochaine carte";
        paused = false;
        shown = null;
        if (live.ButtonPressed && generator is ILiveMapGenerator source)
        {
            session = new(token);
            phase.Text = source.FirstStage + "  ·  0 %";
        }
        ToggleLive(session != null);
        return session;
    }

    private void ToggleLive(bool enabled)
    {
        history.Visible = enabled && history.Text.Length > 0;
        phase.Visible = enabled;
        progress.Visible = enabled;
        play.Visible = pause.Visible = step.Visible = enabled;
        RefreshControls();
    }

    private void RefreshControls()
    {
        pause.Disabled = session == null || paused;
        play.Disabled = session == null || !paused;
        step.Disabled = session == null || !paused || shown == null;
    }

    private void Pause()
    {
        paused = true;
        RefreshControls();
        if (shown is { } stage)
            DescribeStage(stage);
        else
            phase.Text += "  ·  Pause demandée";
    }

    private void Play()
    {
        paused = false;
        Advance();
    }

    private void Advance()
    {
        if (shown is { } stage)
        {
            phase.Text = $"{stage.NextName ?? "Finalisation"}  ·  {stage.Percent} %";
            shown = null;
            session!.Advance();
        }
        else
            phase.Text = phase.Text.Replace("  ·  Pause demandée", string.Empty, StringComparison.Ordinal);
        RefreshControls();
    }

    private void DescribeStage(PreviewStage stage)
    {
        string prefix = paused ? "Pause  ·  " : string.Empty;
        phase.Text = $"{prefix}{stage.Name}  ·  {stage.Percent} %";
    }

    private void Preview(double delta)
    {
        if (session == null)
            return;
        if (session.TryRead(out var stage, out var pixels))
        {
            view.ShowPreview(stage, pixels);
            GetNode<Control>("%NetworkKey").Visible = false;
            Inspect("Aperçu provisoire  ·  " + stage.Name);
            elapsed = stage.Elapsed;
            shown = stage;
            remaining = PreviewSeconds;
            if (stage.Index > 1)
                history.Text += "\n";
            history.Text += $"{stage.Index}/{stage.Total}   {stage.Name}    ·    {stage.Duration.TotalMilliseconds:0} ms";
            history.Visible = true;
            progress.Value = stage.Percent;
            DescribeStage(stage);
            RefreshControls();
            return;
        }
        if (shown != null && !paused)
        {
            remaining -= delta;
            if (remaining <= 0)
                Advance();
        }
    }

    private void EndPreview(bool success)
    {
        if (session == null)
            return;
        session.Dispose();
        session = null;
        shown = null;
        view.EndPreview();
        RefreshControls();
        if (success)
        {
            phase.Text = $"Terminé  ·  100 %  ·  {elapsed.TotalSeconds:0.00} s";
            return;
        }
        phase.Text = "Aperçu interrompu";
        GetNode<Control>("%NetworkKey").Visible = layers != null && (network.ButtonPressed || entities.ButtonPressed);
        Inspect(layers == null ? "Aucune carte validée" : "Survolez la carte pour explorer le terrain");
    }

    private void Cancel() => cancellation?.Cancel();

    private void Busy(bool busy)
    {
        focusHouse.Disabled = busy;
        live.Disabled = busy;
        generate.Disabled = busy;
        generate.Visible = !busy;
        cancel.Visible = busy;
    }

    public override void _Process(double delta)
    {
        Preview(delta);
        if (pending is not { IsCompleted: true } work)
            return;
        pending = null;
        using var owner = cancellation!;
        cancellation = null;
        Busy(false);
        if (editingTrees)
        {
            FinishTreeEdit(work);
            return;
        }
        EndPreview(work.IsCompletedSuccessfully && !owner.IsCancellationRequested);
        if (work.Exception?.GetBaseException() is Exception error)
        {
            status.Text = error switch
            {
                ArgumentException { ParamName: nameof(WaterRequest.WaterfallPercent) } => "Seuil des cascades trop bas pour les rapides.",
                ArgumentException when error.Message.StartsWith("Progression ·", StringComparison.Ordinal) => error.Message,
                ArgumentException when error.Message.StartsWith("Exploration ·", StringComparison.Ordinal) => error.Message,
                ArgumentException when error.Message.StartsWith("Camps ·", StringComparison.Ordinal) => error.Message,
                ArgumentException { ParamName: "connections" or "settlements" or "dungeons" } => error.Message.Split(" (", 2)[0],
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
        nextHouse = 0;
        layers = next;
        network.Disabled = next.Frame.Network == null;
        entities.Disabled = next.Frame.Entities == null;
        if ((network.Disabled && network.ButtonPressed) || (entities.Disabled && entities.ButtonPressed))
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
        focusHouse.Visible = false;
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
            4 => (views.Biomes, BiomeLegend(frame.Request.Biomes, views)),
            _ => (views.Forest, "Sable 0 % · Vert 100 % · Rose Poisson")
        };
        var models = settings.GetNode<OptionButton>("%Model");
        string model = models.GetItemText(frame.Request.Climate?.Model ?? models.Selected);
        legend.Text = $"{model}\n{scale}";
        legend.Visible = true;
        compare.Text = active ? "Revenir au climat actuel" : "Voir le climat précédent";
        Inspect($"Climat · {model}  ·  Survolez la carte pour lire les valeurs");
        view.ShowMap(frame, colors);
    }

    private static string BiomeLegend(BiomeRequest? request, ClimateViews views)
    {
        int count = views.BiomeCount;
        if (request == null)
            return $"{count} biomes";
        string nuclei = request.Regions == 1 ? "1 noyau" : $"{request.Regions} noyaux";
        string text = $"{count} biomes  ·  {nuclei} de Voronoï";
        if (views.TerritoryCount > 0)
            text += $"\n{views.TerritoryCount} territoires  ·  Difficulté au survol";
        return text;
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
        GetNode<Control>("%NetworkKey").Visible = network.ButtonPressed || entities.ButtonPressed;
        focusHouse.Visible = entities.ButtonPressed && layers.Frame.Entities is { HouseAnchors.Length: > 0 };
        if (entities.ButtonPressed && layers.Frame.Entities is { } objects)
        {
            bool detailed = layers.Frame.Request.Settlements?.CityJson != null;
            string cityColor = detailed ? "Sarcelle" : "Bleu";
            var legend = GetNode<Label>("%NetworkLegend");
            legend.Text = $"{objects.Count} entités  ·  {cityColor} · Villes     Menthe · Villages\nOr · Maisons   Rose · Entrées   Vert · Arbres\nVert citron · Herbes hautes   Gris · Rochers\nRouge · Baies     Cyan · Fer";
            if (detailed)
                legend.Text += "\nIvoire · Rues     Sable · Place     Corail · Portes\nViolet · Hôtel     Vert · Épicerie     Orange · Forge";
            if (objects.EditTree != null)
                legend.Text += "\nClic droit · Couper / restaurer     Maj + clic droit · Recharger";
            view.ShowMap(layers.Frame, objects.Colors, objects);
            return;
        }
        if (network.ButtonPressed && layers.Frame.Network is { } overlay)
        {
            colors = overlay.Colors;
            GetNode<Label>("%NetworkLegend").Text = NetworkLegend(overlay) +
                "\nCyan · Débarquement     Sable · Plage sans sortie\nViolet · Falaises     Vert · Marais\nBleu · Inondable";
            if (overlay.DungeonCount > 0)
            {
                string count = overlay.DungeonCount == 1 ? "1 donjon" : $"{overlay.DungeonCount} donjons";
                GetNode<Label>("%NetworkLegend").Text += $"\nPrune · {count}     Magenta · Entrée";
            }
            if (overlay.CampCount > 0)
                GetNode<Label>("%NetworkLegend").Text +=
                    $"\nCamps · {overlay.CampCount}     Orange · Desservi     Vert clair · Isolé";
            if (overlay.RuinCount > 0 || overlay.MonumentCount > 0)
                GetNode<Label>("%NetworkLegend").Text +=
                    $"\nOcre · Ruines {overlay.RuinCount}     Turquoise · Monuments {overlay.MonumentCount}";
            if (overlay.CrossingCount > 0)
            {
                string count = overlay.CrossingCount == 1 ? "1 franchissement" : $"{overlay.CrossingCount} franchissements";
                GetNode<Label>("%NetworkLegend").Text +=
                    $"\nFrontières · {count}\nRose · Événement     Orange · Géographie";
            }
        }
        view.ShowMap(layers.Frame, colors);
    }

    private void FocusHouse()
    {
        if (pending != null || layers?.Frame.Entities?.HouseAnchors is not { Length: > 0 } anchors)
            return;
        view.FocusTile(anchors[nextHouse]);
        nextHouse = (nextHouse + 1) % anchors.Length;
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
        live.Toggled -= ToggleLive;
        play.Pressed -= Play;
        pause.Pressed -= Pause;
        step.Pressed -= Advance;
        display.ItemSelected -= SelectClimate;
        compare.Toggled -= Compare;
        generate.Pressed -= Start;
        cancel.Pressed -= Cancel;
        view.TreeRequested -= EditTree;
        view.Inspected -= Inspect;
        view.ZoomChanged -= ShowZoom;
        altitude.Toggled -= Switch;
        regions.Toggled -= Switch;
        network.Toggled -= Switch;
        entities.Toggled -= Switch;
        focusHouse.Pressed -= FocusHouse;
        GetNode<Button>("%Relief").Toggled -= Switch;
        if (pending == null)
            return;
        var owner = cancellation!;
        var stream = session;
        owner.Cancel();
        _ = pending.ContinueWith(task =>
        {
            if (task.Exception != null)
                Console.Error.WriteLine(task.Exception);
            stream?.Dispose();
            owner.Dispose();
        }, TaskScheduler.Default);
        pending = null;
        cancellation = null;
    }
}
