using System;
using System.Threading;

namespace MapGenerator.Core;

internal static class RockGenerator
{
    private static readonly EntityModel Rock = new("rock", 1, 1, 0, 0);
    private static readonly EntityModel Outcrop = new("outcrop", 5, 3, 2, 1);

    internal static void Place(WorldProfile profile, Layer<short> heights, Layer<byte> blocked,
        EntityStore store, int threads, int blockSize, CancellationToken token)
    {
        var grid = profile.Grid;
        ulong seed = new RandomStream(profile.Seed, "rocks.v1").Next();
        var anchors = PoissonDisk.Sample(grid, seed, 12, threads, blockSize, token);
        int sea = profile.Terrain.SeaLevelMeters;
        int range = profile.Terrain.MaximumMeters - sea;
        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
            {
                if (anchors[x, y] == 0 || blocked[x, y] != 0)
                    continue;
                int height = (heights[x, y] - sea) * 100;
                if (height < 15 * range)
                    continue;
                var model = height >= 30 * range ? Outcrop : Rock;
                var orientation = Heading.North;
                if (model == Outcrop)
                {
                    if (x == 0 || y == 0 || x == grid.Width - 1 || y == grid.Height - 1)
                        continue;
                    // Align the long side with the gentler axis.
                    if (Math.Abs(heights[x + 1, y] - heights[x - 1, y]) > Math.Abs(heights[x, y + 1] - heights[x, y - 1]))
                        orientation = Heading.East;
                }
                var entity = new WorldEntity(FormattableString.Invariant($"rock-{x}-{y}"), model, x, y, orientation);
                VegetationMask.TryPlace(entity, store, blocked);
            }
        }
    }
}
