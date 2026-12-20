using System;
using System.Text.Json.Serialization;

namespace MapGenerator.Core;

[JsonConverter(typeof(JsonStringEnumConverter<ClimateModel>))]
public enum ClimateModel { Latitudinal, Voronoi, Atmospheric }

[JsonConverter(typeof(JsonStringEnumConverter<WindDirection>))]
public enum WindDirection { West, East, North, South }

public sealed record ClimateSettings(
    ClimateModel Model = ClimateModel.Atmospheric,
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
    int Diversity = 85,
    WindDirection Wind = WindDirection.West,
    int WindStrength = 80,
    int Evaporation = 90,
    int MountainEffect = 70,
    int TransportTiles = 180,
    int LatitudeInfluence = 70)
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
        if (!Enum.IsDefined(Wind))
            throw new ArgumentOutOfRangeException(nameof(Wind));
        Range(WindStrength, 0, 100, nameof(WindStrength));
        Range(Evaporation, 0, 100, nameof(Evaporation));
        Range(MountainEffect, 0, 100, nameof(MountainEffect));
        Range(TransportTiles, 1, 4096, nameof(TransportTiles));
        Range(LatitudeInfluence, 0, 100, nameof(LatitudeInfluence));
    }

    private static void Range(int value, int min, int max, string field)
    {
        if (value < min || value > max)
            throw new ArgumentOutOfRangeException(field, value, $"Expected {min} to {max}.");
    }
}
