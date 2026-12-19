using System;
using System.Threading;

namespace MapGenerator.Core;

public sealed record Heightmap(ContinentMap Land, Layer<short> Elevation);

public static class HeightmapGenerator
{
    public static Heightmap Generate(WorldProfile profile, int threads = 0, int blockSize = 64, CancellationToken token = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(threads);
        var land = ContinentGenerator.Generate(profile, token);
        var grid = profile.Grid;
        var blocks = new BlockLayout(grid, blockSize);
        var shore = ShoreDistance.Compute(land.Regions, token);
        var heights = new Layer<short>(grid);
        var chain = new FractalNoise(new PerlinNoise(new RandomStream(profile.Seed, "folds.v1").Next()).Sample, 6);
        var hills = new FractalNoise(new PerlinNoise(new RandomStream(profile.Seed, "hills.v1").Next()).Sample, 7);
        double scale = Math.Min(grid.Width, grid.Height);
        GenerationScheduler.Run([new("relief", [], blocks.Count, Build)], threads, token);
        return LandComponents.Repair(new(land, heights), profile.Terrain, token);

        void Build(int index, CancellationToken cancellation)
        {
            var block = blocks[index];
            for (int y = block.Top; y < block.Bottom; y++)
            {
                cancellation.ThrowIfCancellationRequested();
                for (int x = block.Left; x < block.Right; x++)
                {
                    double u = x / scale, v = y / scale;
                    double texture = hills.Sample(11 * u, 11 * v);
                    double distance = shore[x, y] / scale;
                    if (land.Regions[x, y] == 0)
                    {
                        double depth = 1 - Math.Exp(-distance * 14);
                        heights[x, y] = Altitude(profile.Terrain, -depth * (0.85 + 0.32 * texture));
                        continue;
                    }

                    // A warped zero contour forms a ridge. Broad folds vary its height.
                    double fold = chain.Sample(3 * u + 0.18 * texture, 3 * v);
                    double ridge = Math.Exp(-Math.Abs(fold) * 12);
                    double belt = Math.Clamp(0.52 + 1.6 * hills.Sample(3 * u, 3 * v), 0.03, 1);
                    double inland = 1 - Math.Exp(-distance * 33);
                    double height = 0.13 + 0.2 * texture + profile.Terrain.MountainStrength * belt * (0.18 + 0.82 * ridge);
                    heights[x, y] = Altitude(profile.Terrain, inland * Math.Max(0.01, height));
                }
            }
        }
    }

    private static short Altitude(TerrainSettings settings, double value)
    {
        int sea = settings.SeaLevelMeters;
        if (value <= 0)
            return (short)(sea + Math.Round(Math.Max(-1, value) * (sea - settings.MinimumMeters)));
        return (short)(sea + Math.Max(1, Math.Round(Math.Min(1, value) * (settings.MaximumMeters - sea))));
    }
}
