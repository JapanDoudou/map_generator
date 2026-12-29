using System;
using System.Globalization;
using System.Collections.Generic;
using Godot;

namespace MapGenerator.Editor.Generation;

public partial class MapSettings : VBoxContainer
{
    private LineEdit seed = null!;
    private ButtonGroup sizes = null!;
    private HSlider continents = null!;
    private SpinBox area = null!;
    private double areaRatio;

    private int Side => sizes.GetPressedButton().GetMeta("side").AsInt32();

    public override void _Ready()
    {
        seed = GetNode<LineEdit>("%Seed");
        sizes = GetNode<Button>("%Medium").ButtonGroup;
        continents = GetNode<HSlider>("%Continents");
        area = GetNode<SpinBox>("%Area");
        areaRatio = area.Value * continents.Value / (Side * Side);
        sizes.Pressed += OnSize;
        continents.ValueChanged += OnCount;
        GetNode<Button>("%Randomize").Pressed += Randomize;
        BindFold("%CoastAdvanced");
        BindFold("%ConnectionAdvanced");
        GetNode<OptionButton>("%ConnectionPreset").ItemSelected += ResetPairs;
        ShowPairs(continents.Value);
        BindFold("%ReliefAdvanced");
        BindFold("%WaterAdvanced");
        BindFold("%ClimateAdvanced");
        BindFold("%BiomeAdvanced");
        var model = GetNode<OptionButton>("%Model");
        model.ItemSelected += SelectModel;
        SelectModel(model.Selected);
        BindPresets("%Thermal", "%Heat");
        BindPresets("%Wetness", "%Moisture");
        BindPresets("%Trees", "%Forest");
        BindPresets("%Frequency", "%Basin");
        BindPresets("%Length", "%SourceHeight");
        BindPresets("%Bends", "%Meander");
    }

    private void SelectModel(long index)
    {
        GetNode<Control>("%LatitudeOptions").Visible = index != 1;
        GetNode<Control>("%AtmosphereOptions").Visible = index == 2;
        GetNode<Control>("%WindRow").Visible = index == 2;
        GetNode<Control>("%RegionalOptions").Visible = index == 1;
    }

    private void BindPresets(string row, string field)
    {
        var input = GetNode<SpinBox>(field);
        foreach (Button button in GetNode<HBoxContainer>(row).GetChildren())
        {
            int preset = button.GetMeta("preset").AsInt32();
            button.Toggled += selected =>
            {
                if (selected)
                    input.Value = preset;
            };
            input.ValueChanged += value => button.SetPressedNoSignal(value == preset);
        }
    }

    private void BindFold(string name)
    {
        var control = GetNode<Button>(name);
        string title = control.Text[1..];
        control.Toggled += open => control.Text = (open ? "−" : "+") + title;
    }

    private void Randomize() => seed.Text = Random.Shared.NextInt64().ToString(CultureInfo.InvariantCulture);

    private void OnSize(BaseButton button) => AdjustArea();

    private void OnCount(double count)
    {
        GetNode<Label>("%Count").Text = count.ToString(CultureInfo.InvariantCulture);
        ShowPairs(count);
        AdjustArea();
    }

    private void ResetPairs(long index)
    {
        foreach (OptionButton pair in GetNode<VBoxContainer>("%Pairs").GetChildren())
            pair.Select(0);
    }

    private void ShowPairs(double count)
    {
        GetNode<Control>("%Connections").Visible = count > 1;
        foreach (OptionButton pair in GetNode<VBoxContainer>("%Pairs").GetChildren())
        {
            pair.Visible = pair.GetMeta("second").AsInt32() <= count;
            if (!pair.Visible)
                pair.Select(0);
        }
    }

    private ConnectionRequest ReadConnections()
    {
        var pairs = new List<PairRequest>();
        foreach (OptionButton pair in GetNode<VBoxContainer>("%Pairs").GetChildren())
            if (pair.Visible && pair.Selected > 0)
                pairs.Add(new(pair.GetMeta("first").AsInt32(), pair.GetMeta("second").AsInt32(), pair.Selected - 1));
        return new(GetNode<OptionButton>("%ConnectionPreset").Selected, pairs.ToArray());
    }

    private void AdjustArea() => area.Value = Math.Round(areaRatio * Side * Side / continents.Value);

    internal void SetProfiles(IReadOnlyDictionary<string, string> profiles)
    {
        var list = GetNode<OptionButton>("%WorldCityProfile");
        string selected = list.Text;
        while (list.ItemCount > 1)
            list.RemoveItem(list.ItemCount - 1);
        list.Select(0);
        foreach (var (name, json) in profiles)
        {
            list.AddItem(name);
            list.SetItemMetadata(list.ItemCount - 1, json);
            if (name == selected)
                list.Select(list.ItemCount - 1);
        }
    }

    private string? SelectedProfile()
    {
        var list = GetNode<OptionButton>("%WorldCityProfile");
        return list.Selected > 0 ? list.GetSelectedMetadata().AsString() : null;
    }

    public MapRequest Read()
    {
        if (!ulong.TryParse(seed.Text, NumberStyles.None, CultureInfo.InvariantCulture, out ulong number))
            throw new FormatException("La graine doit être un entier positif ou nul.");
        return new(Side, number, (int)continents.Value, (int)area.Value, (int)GetNode<SpinBox>("%Gap").Value,
            GetNode<HSlider>("%Roughness").Value, GetNode<HSlider>("%Strength").Value,
            (short)-GetNode<SpinBox>("%Depth").Value, (short)GetNode<SpinBox>("%Summit").Value,
            new((int)GetNode<SpinBox>("%Basin").Value, (int)GetNode<SpinBox>("%SourceHeight").Value,
                (int)GetNode<SpinBox>("%Rain").Value, (int)GetNode<SpinBox>("%RiverThreshold").Value,
                (int)GetNode<SpinBox>("%RiverWidth").Value, (int)GetNode<SpinBox>("%BedDepth").Value,
                (int)GetNode<SpinBox>("%Meander").Value, (int)GetNode<SpinBox>("%GradeDistance").Value,
                (int)GetNode<SpinBox>("%Rapids").Value, (int)GetNode<SpinBox>("%Waterfall").Value),
            GetNode<SpinBox>("%PhysicalScale").Value, ReadClimate(),
            new((int)GetNode<SpinBox>("%BiomeCount").Value, (int)GetNode<SpinBox>("%BiomeArea").Value,
                (int)GetNode<SpinBox>("%BiomeRegions").Value, (int)GetNode<SpinBox>("%BiomeSmoothing").Value), ReadConnections(),
            new((int)GetNode<SpinBox>("%BridgeSpan").Value, (int)GetNode<SpinBox>("%BridgeRise").Value),
            GetNode<Button>("%Settlements").ButtonPressed
                ? new((int)GetNode<SpinBox>("%Cities").Value, (int)GetNode<SpinBox>("%Villages").Value, SelectedProfile())
                : null);
    }

    private ClimateRequest ReadClimate() => new(
        GetNode<OptionButton>("%Model").Selected,
        (int)GetNode<SpinBox>("%Heat").Value,
        (int)GetNode<SpinBox>("%Moisture").Value,
        (int)GetNode<SpinBox>("%Forest").Value,
        (int)GetNode<SpinBox>("%WaterReachTiles").Value,
        (int)GetNode<SpinBox>("%LapseRate").Value,
        (int)GetNode<SpinBox>("%WarpPercent").Value,
        (int)GetNode<SpinBox>("%EquatorPercent").Value,
        (int)GetNode<SpinBox>("%BeltPercent").Value,
        (int)GetNode<SpinBox>("%PolarC").Value,
        (int)GetNode<SpinBox>("%EquatorAridity").Value,
        (int)GetNode<SpinBox>("%ClimateRegions").Value,
        (int)GetNode<SpinBox>("%RegionSpread").Value,
        (int)GetNode<SpinBox>("%Transition").Value,
        (int)GetNode<SpinBox>("%Diversity").Value,
        GetNode<OptionButton>("%Wind").Selected,
        (int)GetNode<SpinBox>("%WindStrength").Value,
        (int)GetNode<SpinBox>("%Evaporation").Value,
        (int)GetNode<SpinBox>("%MountainEffect").Value,
        (int)GetNode<SpinBox>("%TransportTiles").Value,
        (int)GetNode<SpinBox>("%LatitudeInfluence").Value);

    public override void _ExitTree()
    {
        GetNode<OptionButton>("%Model").ItemSelected -= SelectModel;
        GetNode<OptionButton>("%ConnectionPreset").ItemSelected -= ResetPairs;
        sizes.Pressed -= OnSize;
        continents.ValueChanged -= OnCount;
        GetNode<Button>("%Randomize").Pressed -= Randomize;
    }
}
