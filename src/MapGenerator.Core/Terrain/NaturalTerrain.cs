using System.Threading;

namespace MapGenerator.Core;

public sealed record NaturalTerrain(Heightmap Relief, DrainageMap Water, Layer<int> Downstream, RunoffMap Runoff)
{
    public static NaturalTerrain Generate(WorldProfile profile, int threads = 0, int blockSize = 64, CancellationToken token = default)
    {
        var relief = HeightmapGenerator.Generate(profile, threads, blockSize, token);
        var water = PriorityFlood.Compute(relief.Elevation, profile.Terrain.SeaLevelMeters, token: token);
        var downstream = FlowDirections.Compute(water, token);
        var settings = profile.Hydrology;
        var runoff = Core.Runoff.Compute(downstream, relief.Elevation, profile.Terrain.SeaLevelMeters,
            settings.MinimumBasinTiles, settings.MinimumHeightMeters, uniformRainfall: (ushort)settings.Rainfall, token: token);
        return new(relief, water, downstream, runoff);
    }
}
