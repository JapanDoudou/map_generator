using System.Threading;

namespace MapGenerator.Editor.Generation;

public sealed record WaterRequest(int MinimumBasinTiles, int MinimumHeightMeters, int Rainfall);

public sealed record MapRequest(int Side, ulong Seed, int Continents, int MinimumArea, int SeaGap,
    double CoastRoughness, double MountainStrength, short MinimumMeters, short MaximumMeters, WaterRequest? Water = null);

// Row-major RGB8, signed meters and region identifiers. Region zero marks water.
// Ownership passes to the caller when Generate returns.
public sealed record MapFrame(MapRequest Request, byte[] Colors, short[] Heights, int[] Regions)
{
    // Optional row-major neighbor indices, -1 for ocean and -2 for lake.
    public const int Lake = -2;
    public int[]? Downstream { get; init; }

    public long[]? Discharge { get; init; }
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
        if (next is >= 0)
            text += $"  ·  Aval {next % side}, {next / side}";
        if (Discharge != null)
        {
            string label = Sources?[index] == true ? "Source  ·  " : "";
            text += $"\n{label}Débit relatif {Discharge[index]}";
        }
        return text;
    }
}

public interface IMapGenerator
{
    MapFrame Generate(MapRequest request, CancellationToken token);
}
