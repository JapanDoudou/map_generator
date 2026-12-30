using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Godot;

namespace MapGenerator.Editor.Generation;

public partial class CityPanel : HBoxContainer
{
    private ICityGenerator generator = null!;
    private Action<IReadOnlyDictionary<string, string>> publish = null!;
    private readonly Dictionary<string, string> profiles = new(StringComparer.OrdinalIgnoreCase);
    private string directory = null!;
    private readonly CancellationTokenSource lifetime = new();
    private Button generate = null!;
    private OptionButton list = null!;
    private Label status = null!;
    private LineEdit nameField = null!;
    private MapView view = null!;
    private Task<CityFrame>? pending;
    private int side;
    private string directoryText = string.Empty;

    private void Report(string message) => status.Text = message + directoryText;

    internal void Configure(ICityGenerator adapter, Action<IReadOnlyDictionary<string, string>> publishProfiles)
    {
        generator = adapter;
        publish = publishProfiles;
        directory = ProjectSettings.GlobalizePath("user://cities");
        list = GetNode<OptionButton>("%CityProfiles");
        generate = GetNode<Button>("%CreateCity");
        status = GetNode<Label>("%CityStatus");
        nameField = GetNode<LineEdit>("%ProfileName");
        view = GetNode<MapView>("%CityMap");
        generate.Pressed += Generate;
        GetNode<Button>("%SaveCity").Pressed += Save;
        GetNode<Button>("%LoadCity").Pressed += LoadSelected;
        GetNode<Button>("%ResetCity").Pressed += view.ResetView;
        Apply(generator.Standard);
        var standard = list.Text;
        profiles.Add(standard, generator.Write(generator.Standard));
        try
        {
            Directory.CreateDirectory(directory);
            foreach (string file in Directory.EnumerateFiles(directory, "*.json").Order(StringComparer.Ordinal))
            {
                try
                {
                    var value = generator.Read(File.ReadAllText(file));
                    profiles.TryAdd(Path.GetFileNameWithoutExtension(file), generator.Write(value));
                }
                catch (Exception error) when (error is JsonException or ArgumentException or IOException)
                {
                    Report($"{Path.GetFileName(file)} · {error.Message}");
                    GD.PushWarning(status.Text);
                }
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Report(error.Message);
        }
        Refresh(standard);
    }

    private void Refresh(string selected)
    {
        while (list.ItemCount > 1)
            list.RemoveItem(list.ItemCount - 1);
        foreach (string name in profiles.Keys.Skip(1))
        {
            list.AddItem(name);
            if (name.Equals(selected, StringComparison.OrdinalIgnoreCase))
                list.Select(list.ItemCount - 1);
        }
        publish(profiles);
    }

    internal void Open()
    {
        if (pending == null && view.Pixels.IsEmpty())
            Generate();
    }

    private void Apply(CitySettings settings)
    {
        GetNode<SpinBox>("%CitySide").Value = settings.Side;
        GetNode<SpinBox>("%Plaza").Value = settings.Plaza;
        GetNode<SpinBox>("%Streets").Value = settings.Streets;
        GetNode<SpinBox>("%Buildings").Value = settings.Buildings;
        GetNode<SpinBox>("%Slope").Value = settings.Slope;
    }

    private CitySettings Read()
    {
        int Number(string field) => (int)GetNode<SpinBox>(field).Value;
        return new(Number("%CitySide"), Number("%Plaza"), Number("%Streets"), Number("%Buildings"), Number("%Slope"));
    }

    private void Save()
    {
        string name = nameField.Text.Trim();
        if (name.Length == 0 || name.Equals(list.GetItemText(0), StringComparison.OrdinalIgnoreCase)
            || name.Any(c => !char.IsLetterOrDigit(c) && c is not (' ' or '-' or '_')))
        {
            Report("Choisissez un nom personnel avec lettres, chiffres, espaces, tirets ou soulignés.");
            return;
        }
        try
        {
            string json = generator.Write(Read());
            string file = Path.Combine(directory, name + ".json");
            File.WriteAllText(file + ".tmp", json);
            File.Move(file + ".tmp", file, true);
            profiles[name] = json;
            Refresh(name);
            Report($"Profil enregistré · {name}");
        }
        catch (Exception error) when (error is ArgumentException or IOException or UnauthorizedAccessException)
        {
            Report(error.Message);
        }
    }

    private void LoadSelected()
    {
        Apply(generator.Read(profiles[list.Text]));
        nameField.Text = list.Selected == 0 ? string.Empty : list.Text;
        Generate();
    }

    private void Generate()
    {
        if (pending != null)
            return;
        if (!ulong.TryParse(GetNode<LineEdit>("%CitySeed").Text, NumberStyles.None, CultureInfo.InvariantCulture, out ulong seed))
        {
            Report("La graine doit être un entier positif ou nul.");
            return;
        }
        var settings = Read();
        int relief = GetNode<OptionButton>("%CityRelief").Selected;
        var gates = GetNode<HBoxContainer>("%Gates").GetChildren().OfType<Button>()
            .Where(b => b.ButtonPressed).Select(b => b.GetIndex()).ToArray();
        side = settings.Side;
        Report("Génération…");
        generate.Disabled = true;
        GetNode<Button>("%LoadCity").Disabled = true;
        var token = lifetime.Token;
        var adapter = generator;
        pending = Task.Run(() => adapter.Generate(settings, seed, relief, gates, token), token);
    }

    public override void _Process(double delta)
    {
        if (pending is not { IsCompleted: true } result)
            return;
        pending = null;
        generate.Disabled = false;
        GetNode<Button>("%LoadCity").Disabled = false;
        if (result.Exception is { } failure)
        {
            Report(failure.GetBaseException().Message);
            return;
        }
        if (result.IsCanceled)
            return;
        var frame = result.Result;
        view.ShowCity(side, frame.Colors);
        directoryText = $"\nLieux d’intérêt · entrées (x, y)\n{frame.Directory}";
        Report($"{side} × {side}  ·  {frame.BlockCount} îlots  ·  {frame.HouseCount}/{frame.ParcelCount} parcelles bâties");
    }

    public override void _ExitTree()
    {
        lifetime.Cancel();
        lifetime.Dispose();
        pending = null;
    }
}
