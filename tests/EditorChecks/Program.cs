using System;
using System.IO;
using System.Threading;
using MapGenerator.Editor.Generation;
using MapGenerator.Editor.Adapters.Core;

var request = new MapRequest(1024, 77, 3, 75000, 12, 0.22, 1, -2400, 4200);
var urban = new TerrainGenerator().Generate(request with
{
    Settlements = new(2, 1, """{"version":1,"side":32}""")
}, CancellationToken.None);
if (urban.Entities is not { HouseAnchors.Length: > 6 })
    throw new InvalidOperationException("MG-102 city profile");
foreach (var (color, name) in new[] { (0xbb91ff, "Hôtel"), (0x9ce45a, "Épicerie"), (0xff8844, "Forge") })
{
    var pixels = urban.Entities.Colors;
    int offset = pixels.AsSpan().IndexOf([(byte)(color >> 16), (byte)(color >> 8), (byte)color]);
    if (offset < 0 || urban.Entities.Inspect(offset / 3)?.Contains(name, StringComparison.Ordinal) != true)
        throw new InvalidOperationException($"MG-103 inspection {name}");
}
var invalid = new MapFrame(request with { Side = 2 }, new byte[12], new short[4], new int[4])
{
    Entities = new(new byte[12], 1, [4], _ => null)
};
try
{
    MapLayers.Create(invalid, new uint[4], CancellationToken.None);
    throw new InvalidOperationException("MG-046 invalid anchor");
}
catch (ArgumentException error) when (error.Message.Contains("ancre", StringComparison.Ordinal))
{
    // Reject a focus target outside the displayed grid.
}
var map = Generate(new TerrainGenerator());
var alternate = Generate(new Alternate());
if (map.Colors.Length != 3 * 1024 * 1024 || map.Heights.Length != 1024 * 1024 || map.Regions.Length != 1024 * 1024)
    throw new InvalidOperationException("MG-087 shape");
if (map.Colors.AsSpan().SequenceEqual(alternate.Colors) || alternate.Heights[0] != 123)
    throw new InvalidOperationException("MG-087 replacement");
if (map.Downstream?.Length != 1024 * 1024 || alternate.Downstream != null)
    throw new InvalidOperationException("MG-037 optional directions");
if (!map.Inspect(0).Contains("Océan") || !alternate.Inspect(0).Contains("123 m"))
    throw new InvalidOperationException("MG-037 ocean and fallback");
if (map.Climate?.Length != map.Regions.Length || alternate.Climate != null || !map.Inspect(0).Contains("°C"))
    throw new InvalidOperationException("MG-041 optional climate");
try
{
    MapLayers.Create(map with { Climate = [] }, new uint[4], CancellationToken.None);
    throw new InvalidOperationException("MG-041 truncated climate");
}
catch (ArgumentException error) when (error.Message.Contains("climat", StringComparison.Ordinal))
{
    // Reject partial readings.
}
if (map.Views == null || alternate.Views != null)
    throw new InvalidOperationException("MG-095 optional climate views");
if (map.Views.BiomeCount != 2 || map.Climate[0].Biome != null)
    throw new InvalidOperationException("MG-042 defaults and ocean");
try
{
    MapLayers.Create(map with { Views = map.Views with { Biomes = [] } }, new uint[4], CancellationToken.None);
    throw new InvalidOperationException("MG-042 truncated biomes");
}
catch (ArgumentException error) when (error.Message.Contains("biomes", StringComparison.Ordinal))
{
    // Reject partial biome views.
}
try
{
    MapLayers.Create(map with { Views = map.Views with { Forest = [] } }, new uint[4], CancellationToken.None);
    throw new InvalidOperationException("MG-095 truncated views");
}
catch (ArgumentException error) when (error.Message.Contains("vues", StringComparison.Ordinal))
{
    // Reject malformed RGB data before uploading it.
}
int lake = Array.IndexOf(map.Downstream, MapFrame.Lake);
int land = Array.FindIndex(map.Regions, id => id > 0);
int next = map.Downstream[land];
if (lake < 0 || !map.Inspect(lake).Contains("Lac") || next < 0 || !map.Inspect(land).Contains($"Aval {next % 1024}, {next / 1024}"))
    throw new InvalidOperationException("MG-037 lake and downstream inspection");
try
{
    MapLayers.Create(map with { Downstream = [0] }, new uint[4], CancellationToken.None);
    throw new InvalidOperationException("MG-037 truncated directions");
}
catch (ArgumentException error) when (error.Message.Contains("directions aval", StringComparison.Ordinal))
{
    // A malformed layer must fail before display.
}
if (map.Discharge == null || map.Sources == null || alternate.Discharge != null)
    throw new InvalidOperationException("MG-038 optional runoff");
int spring = Array.IndexOf(map.Sources, true);
if (spring < 0 || !map.Inspect(spring).Contains("Source") || !map.Inspect(spring).Contains($"Débit relatif {map.Discharge[spring]}"))
    throw new InvalidOperationException("MG-038 inspect spring");
try
{
    MapLayers.Create(map with { Discharge = [] }, new uint[4], CancellationToken.None);
    throw new InvalidOperationException("MG-038 truncated runoff");
}
catch (ArgumentException error) when (error.Message.Contains("apports", StringComparison.Ordinal))
{
    // Reject incomplete optional hydrology layers.
}
long received = 0;
int contributing = 0;
for (int i = 0; i < map.Downstream.Length; i++)
{
    if (map.Downstream[i] < 0)
        received += map.Discharge[i];
    else
        contributing++;
    if (map.Sources[i] && (map.Heights[i] < 800 || map.Discharge[i] < 128 || map.Colors[i * 3 + 2] != 255))
        throw new InvalidOperationException($"MG-038 source thresholds and marker {i} {map.Heights[i]} {map.Discharge[i]} {map.Colors[i * 3 + 2]}");
}
if (received != contributing)
    throw new InvalidOperationException("MG-038 water balance");
Console.WriteLine($"MG-038 {Array.FindAll(map.Sources, value => value).Length} sources, {received} units, {map.Inspect(spring)}");
if (map.Currents?.Length != map.Regions.Length || alternate.Currents != null || !map.Inspect(spring).Contains("Pente"))
    throw new InvalidOperationException("MG-040 optional currents");
foreach (string label in new[] { "Eau calme", "Rapides", "Cascade" })
{
    int index = Array.FindIndex(map.Currents, cell => cell.Label == label);
    if (index < 0 || !map.Inspect(index).Contains(label) || map.Downstream[index] < 0)
        throw new InvalidOperationException($"MG-040 missing {label}");
    Console.WriteLine(map.Inspect(index));
}
try
{
    MapLayers.Create(map with { Currents = [] }, new uint[4], CancellationToken.None);
    throw new InvalidOperationException("MG-040 truncated currents");
}
catch (ArgumentException error) when (error.Message.Contains("courants", StringComparison.Ordinal))
{
    // Reject a truncated layer before display.
}
int straight = 0, longest = 0, axes = 0;
for (int i = 0; i < map.Downstream.Length; i++)
{
    if (map.ChannelWidths![i] <= 0)
        continue;
    axes++;
    int delta = map.Downstream[i] - i;
    int length = 0;
    for (int j = i; map.Downstream[j] >= 0 && map.Downstream[j] - j == delta; j += delta)
        length++;
    longest = Math.Max(longest, length);
    if (length >= 20)
        straight++;
}
Console.WriteLine($"MG-090 {straight} straight windows, longest {longest}, {axes} axes");
if (axes < 8000 || straight > 100)
    throw new InvalidOperationException("MG-090 excessive straight reaches");
foreach (ulong seed in new ulong[] { 77, 78 })
{
    var sample = request with { Seed = seed, Side = 512, MinimumArea = 18750 };
    var standard = Measure(sample, 128, 800);
    var few = Measure(sample, 512, 800);
    var many = Measure(sample, 32, 800);
    var shorter = Measure(sample, 128, 0);
    var longer = Measure(sample, 128, 1600);
    if (few.Count >= standard.Count || standard.Count >= many.Count)
        throw new InvalidOperationException("MG-092 source count");
    if (shorter.Length >= standard.Length || standard.Length >= longer.Length)
        throw new InvalidOperationException("MG-092 mean river length");
}
var coastal = new TerrainGenerator().Generate(request with
{
    Side = 512,
    MinimumArea = 18750,
    Connections = new(1, [])
}, CancellationToken.None);
if (coastal.Network == null || alternate.Network != null || coastal.Network.BridgeCount != 1)
    throw new InvalidOperationException("MG-044 optional bridge overlay");
int bridgeIndex = -1;
foreach (var entry in coastal.Network.Labels)
    if (coastal.Regions[entry.Key] == 0 && coastal.Inspect(entry.Key).Contains("Pont 1–2"))
        bridgeIndex = entry.Key;
if (bridgeIndex < 0 || coastal.Network.Colors.AsSpan().SequenceEqual(coastal.Colors))
    throw new InvalidOperationException("MG-044 sea under bridge");
try
{
    MapLayers.Create(map with { Network = coastal.Network }, new uint[4], CancellationToken.None);
    throw new InvalidOperationException("MG-044 truncated network");
}
catch (ArgumentException error) when (error.Message.Contains("réseau", StringComparison.Ordinal))
{
    // Reject a preview from a different grid.
}
File.WriteAllBytes(args[0] + ".network", coastal.Network.Colors);
var populated = new TerrainGenerator().Generate(coastal.Request with { Settlements = new(2, 1) }, CancellationToken.None);
if (populated.Network is not { CityCount: 6, VillageCount: 3 } populatedView ||
    !populated.Colors.AsSpan().SequenceEqual(coastal.Colors) ||
    populatedView.Colors.AsSpan().SequenceEqual(coastal.Network.Colors))
    throw new InvalidOperationException("MG-045 settlement overlay");
if (populated.Entities is not { Count: > 15, HouseAnchors.Length: 6 } entities ||
    coastal.Entities is not { Count: > 0, HouseAnchors.Length: 0 } || alternate.Entities != null)
    throw new InvalidOperationException("MG-046 entity overlay");
try
{
    MapLayers.Create(map with { Entities = entities }, new uint[4], CancellationToken.None);
    throw new InvalidOperationException("MG-046 invalid RGB length");
}
catch (ArgumentException error) when (error.Message.Contains("entités", StringComparison.Ordinal))
{
    // Reject a preview from a different grid.
}
File.WriteAllBytes(args[0] + ".entities", entities.Colors);
File.WriteAllBytes(args[0] + ".populated", populatedView.Colors);
File.WriteAllBytes(args[0], map.Colors);

static (int Count, double Length) Measure(MapRequest sample, int basin, int altitude)
{
    var water = new WaterRequest(basin, altitude, 1, 512, 5, 2, 70, 3, 1200, 3500);
    var frame = new TerrainGenerator().Generate(sample with { Water = water }, CancellationToken.None);
    int count = 0;
    double total = 0;
    for (int i = 0; i < frame.Sources!.Length; i++)
    {
        if (!frame.Sources[i])
            continue;
        count++;
        for (int j = i; frame.Downstream![j] >= 0; j = frame.Downstream[j])
        {
            int step = Math.Abs(frame.Downstream[j] - j);
            total += step == 1 || step == sample.Side ? 1 : Math.Sqrt(2);
        }
    }
    if (count == 0)
        throw new InvalidOperationException("MG-092 missing sources");
    Console.WriteLine($"MG-092 {sample.Seed} {basin}/{altitude}: {count} sources, {total / count:F1} tiles");
    return (count, total / count);
}

MapFrame Generate(IMapGenerator generator) => generator.Generate(request, CancellationToken.None);

internal sealed class Alternate : IMapGenerator
{
    public MapFrame Generate(MapRequest request, CancellationToken token)
    {
        int count = request.Side * request.Side;
        var heights = new short[count];
        Array.Fill(heights, (short)123);
        return new(request, new byte[count * 3], heights, new int[count]);
    }
}
