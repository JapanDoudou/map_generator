using System.Threading;

namespace MapGenerator.Editor.Generation;

public sealed record MapRequest(int Side, ulong Seed, int Continents, int MinimumArea, int SeaGap,
    double CoastRoughness, double MountainStrength, short MinimumMeters, short MaximumMeters);

// Row-major RGB8, signed meters and region identifiers. Zero marks ocean.
// Ownership passes to the caller when Generate returns.
public sealed record MapFrame(MapRequest Request, byte[] Colors, short[] Heights, int[] Regions);

public interface IMapGenerator
{
    MapFrame Generate(MapRequest request, CancellationToken token);
}
