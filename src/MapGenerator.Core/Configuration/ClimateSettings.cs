using System;
using System.Text.Json.Serialization;

namespace MapGenerator.Core;

[JsonConverter(typeof(JsonStringEnumConverter<ClimateModel>))]
public enum ClimateModel { Latitudinal, Voronoi }

public sealed record ClimateSettings(
    ClimateModel Model = ClimateModel.Latitudinal,
    int Heat = 0,
    int Moisture = 0,
    int Forest = 100,
    int WaterReachTiles = 12,
    int LapseRate = 6,
    int WarpPercent = 50,
    int EquatorPercent = 50,
    int BeltPercent = 100,
    int PolarC = -23,
    int EquatorAridity = 0,
    int Regions = 16,
    int RegionSpread = 35,
    int Transition = 45,
    int Diversity = 85)
{
    internal void Validate()
    {
        if (!Enum.IsDefined(Model))
            throw new ArgumentOutOfRangeException(nameof(Model));
        Range(Heat, -20, 20, nameof(Heat));
        Range(Moisture, -60, 60, nameof(Moisture));
        Range(Forest, 0, 200, nameof(Forest));
        Range(WaterReachTiles, 1, 256, nameof(WaterReachTiles));
        Range(LapseRate, 0, 12, nameof(LapseRate));
        Range(WarpPercent, 0, 100, nameof(WarpPercent));
        Range(EquatorPercent, 10, 90, nameof(EquatorPercent));
        Range(BeltPercent, 50, 150, nameof(BeltPercent));
        Range(PolarC, -60, 0, nameof(PolarC));
        Range(EquatorAridity, 0, 100, nameof(EquatorAridity));
        Range(Regions, 2, 64, nameof(Regions));
        Range(RegionSpread, 0, 100, nameof(RegionSpread));
        Range(Transition, 0, 100, nameof(Transition));
        Range(Diversity, 0, 100, nameof(Diversity));
    }

    private static void Range(int value, int min, int max, string field)
    {
        if (value < min || value > max)
            throw new ArgumentOutOfRangeException(field, value, $"Expected {min} to {max}.");
    }
}
