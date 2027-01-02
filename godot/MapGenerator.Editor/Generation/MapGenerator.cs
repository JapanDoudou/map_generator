using System.Collections.Generic;
using System.Threading;

namespace MapGenerator.Editor.Generation;

public sealed record BiomeRequest(int Count, int MinimumAreaTiles, int Regions, int SmoothingPasses);

public sealed record ClimateRequest(
    int Model,
    int Heat,
    int Moisture,
    int Forest,
    int WaterReachTiles,
    int LapseRate,
    int WarpPercent,
    int EquatorPercent,
    int BeltPercent,
    int PolarC,
    int EquatorAridity,
    int Regions,
    int RegionSpread,
    int Transition,
    int Diversity,
    int Wind,
    int WindStrength,
    int Evaporation,
    int MountainEffect,
    int TransportTiles,
    int LatitudeInfluence);

public readonly record struct ClimateReading(short TemperatureC, byte Humidity, byte Forest, string? Biome = null, byte BiomeRegion = 0);

public sealed record ClimateViews(byte[] Temperature, byte[] Humidity, byte[] Forest, byte[] Biomes, int BiomeCount)
{
    public int TerritoryCount { get; init; }
    public System.Func<int, int, string?>? InspectTerritory { get; init; }
}

public sealed record WaterRequest(int MinimumBasinTiles, int MinimumHeightMeters, int Rainfall,
    int RiverDischarge, int MaximumWidthTiles, int BedDepthMeters, int MeanderPercent,
    int GradeDistanceTiles, int RapidsPercent, int WaterfallPercent);

public readonly record struct CurrentReading(float GradePercent, string? Label);

public readonly record struct PairRequest(int First, int Second, int Rule);

public sealed record BridgeRequest(int MaximumSpanTiles, int MaximumRiseMeters);

public sealed record SettlementRequest(int Cities, int Villages, string? CityJson = null);

public delegate EntityView? TreeAction(int index, bool reload, string directory, CancellationToken token);

public sealed record EntityView(byte[] Colors, int Count, int[] HouseAnchors, System.Func<int, string?> Inspect, TreeAction? EditTree = null);

public sealed record NetworkView(byte[] Colors, int BridgeCount, int CityCount, int VillageCount, IReadOnlyDictionary<int, string> Labels)
{
    public int RuinCount { get; init; }
    public int MonumentCount { get; init; }
    public int CampCount { get; init; }
    public int DungeonCount { get; init; }
    public int CrossingCount { get; init; }
}

public sealed record ConnectionRequest(int Preset, PairRequest[] Pairs);

public sealed record MapRequest(int Side, ulong Seed, int Continents, int MinimumArea, int SeaGap,
    double CoastRoughness, double MountainStrength, short MinimumMeters, short MaximumMeters, WaterRequest? Water = null,
    double? MetersPerTile = null, ClimateRequest? Climate = null, BiomeRequest? Biomes = null,
    ConnectionRequest? Connections = null, BridgeRequest? Bridges = null, SettlementRequest? Settlements = null)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public string? ExplorationFile { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public string? CampFile { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public string? ProgressionFile { get; init; }

    internal bool SameTerrain(MapRequest other) => this == (other with
    {
        Climate = Climate,
        Biomes = Biomes,
        Connections = Connections,
        Bridges = Bridges,
        Settlements = Settlements
    });
}

// Row-major RGB8, signed meters and region identifiers. Region zero marks water.
// Ownership passes to the caller when Generate returns.
public sealed record MapFrame(MapRequest Request, byte[] Colors, short[] Heights, int[] Regions)
{
    // Optional row-major neighbor indices, -1 for ocean and -2 for lake.
    public const int Lake = -2;
    public int[]? Downstream { get; init; }

    public long[]? Discharge { get; init; }
    // Signed diameter in tiles. Negative values mark banks, zero is outside the channel.
    public sbyte[]? ChannelWidths { get; init; }
    public CurrentReading[]? Currents { get; init; }
    public ClimateViews? Views { get; init; }
    public ClimateReading[]? Climate { get; init; }
    public EntityView? Entities { get; init; }
    public NetworkView? Network { get; init; }
    public string? ConnectionSummary { get; init; }
    public bool[]? Sources { get; init; }

    public string Inspect(int index)
    {
        int side = Request.Side;
        int region = Regions[index];
        string place = region == 0 ? "Océan" : $"Continent {region}";
        int? next = Downstream?[index];
        if (next == Lake)
            place = "Lac";
        string text = $"X {index % side}  Y {index / side}  ·  {place}  ·  {Heights[index]} m";
        if (Network != null && Network.Labels.TryGetValue(index, out string? feature))
            text += $"  ·  {feature}";
        if (next is >= 0)
            text += $"  ·  Aval {next % side}, {next / side}";
        if (Climate?[index] is { } climate)
            text += $"  ·  {climate.TemperatureC} °C  ·  Humidité {climate.Humidity} %  ·  Forêt {climate.Forest} %";
        if (Climate?[index] is { Biome: not null } reading)
            text += $"  ·  Biome {reading.Biome}  ·  Région {reading.BiomeRegion}";
        if (Views?.InspectTerritory?.Invoke(index % side, index / side) is string territory)
            text += "\n" + territory;
        if (Discharge != null)
        {
            string label = Sources?[index] == true ? "Source  ·  " : "";
            int width = ChannelWidths?[index] ?? 0;
            if (width < 0)
                return text + $"\nRive  ·  Apport local {Discharge[index]}  ·  Rivière {-width} tuiles";
            text += $"\n{label}Débit relatif {Discharge[index]}";
            if (width > 0)
                text += width == 1 ? "  ·  Ruisseau" : $"  ·  Rivière {width} tuiles";
        }
        if (Currents?[index] is { Label: not null } current)
            text += $"  ·  {current.Label}  ·  Pente {current.GradePercent:0.#} %";
        return text;
    }
}

public interface IMapGenerator
{
    MapFrame Generate(MapRequest request, CancellationToken token);
}

public readonly record struct PreviewStage(int Index, int Total, string Name, string? NextName, int Percent,
    System.TimeSpan Duration, System.TimeSpan Elapsed, int Width, int Height);

public delegate void PreviewObserver(PreviewStage stage, System.ReadOnlySpan<byte> pixels);

public interface ILiveMapGenerator : IMapGenerator
{
    string FirstStage { get; }
    MapFrame GenerateLive(MapRequest request, PreviewObserver observer, CancellationToken token);
}
