using System;
using System.Threading;

namespace MapGenerator.Core;

internal static class ForestGenerator
{
    internal const int SpacingTiles = 8;
    private static readonly EntityModel Pine = new("pine", 3, 3, 1, 2);
    private static readonly EntityModel Oak = new("oak", 3, 3, 1, 2);
    private static readonly EntityModel Palm = new("palm", 3, 3, 1, 2);

    // Linear scan in world order keeps the sparse entity index independent of worker completion.
    internal static void Plant(WorldProfile profile, NaturalTerrain terrain, Layer<byte> blocked,
        EntityStore store, int threads, int blockSize, CancellationToken token)
    {
        if (profile.Climate.Forest == 0)
            return;
        var grid = profile.Grid;
        var anchors = PoissonDisk.Sample(grid, profile.Seed, SpacingTiles, threads, blockSize, token);
        var groves = new PerlinNoise(new RandomStream(profile.Seed, "groves.v1").Next());
        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
            {
                if (anchors[x, y] == 0 || blocked[x, y] != 0)
                    continue;
                if (!TryPlant(x, y))
                    continue;
                ulong choice = new RandomStream(profile.Seed, "tree-pair.v1", (ulong)grid.Index(x, y)).Next() % 8;
                if (choice < 2)
                    TryPlant(x + (choice == 0 ? -3 : 3), y);
            }
        }

        bool TryPlant(int x, int y)
        {
            if ((uint)x >= grid.Width)
                return false;
            var species = Select(terrain.Biomes.Types[x, y], terrain.Climate.Forest[x, y], groves, x, y);
            if (species == null)
                return false;
            var tree = new WorldEntity(FormattableString.Invariant($"tree-{x}-{y}"), species, x, y, Heading.North);
            var area = tree.Area;
            if (!Clear(area, blocked))
                return false;
            store.Add(tree);
            for (int row = area.Y; row < area.Bottom; row++)
                for (int column = area.X; column < area.Right; column++)
                    blocked[column, row] = 1;
            return true;
        }
    }

    private static EntityModel? Select(byte biome, byte potential, PerlinNoise groves, int x, int y)
    {
        if (potential == 0)
            return null;
        double threshold = 45 + 65 * groves.Sample(x / 64d, y / 64d) + 25 * groves.Sample(x / 17d, y / 17d);
        double suitability = potential * (biome is 3 or 6 ? 0.45 : 1);
        if (suitability < Math.Max(1, threshold))
            return null;
        return biome switch
        {
            2 => Pine,
            3 or 5 => Oak,
            6 or 7 => Palm,
            _ => null
        };
    }

    private static bool Clear(TileArea area, Layer<byte> blocked)
    {
        if (!area.Fits(blocked.Grid))
            return false;
        for (int y = area.Y; y < area.Bottom; y++)
            for (int x = area.X; x < area.Right; x++)
                if (blocked[x, y] != 0)
                    return false;
        return true;
    }
}
