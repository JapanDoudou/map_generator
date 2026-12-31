using System;
using System.Collections.Generic;
using System.Threading;

namespace MapGenerator.Core;

internal sealed class ResourceSites
{
    private static readonly EntityModel Berry = new("berry", 1, 1, 0, 0);
    private static readonly EntityModel Iron = new("iron", 7, 1, 3, 0);
    private readonly List<WorldEntity> bushes = new();
    private readonly List<WorldEntity> veins = new();

    // Survey the terrain in world order before reservations. The anchor owns the entire vein.
    internal static ResourceSites Survey(WorldProfile profile, NaturalTerrain terrain, int threads, int blockSize, CancellationToken token)
    {
        var sites = new ResourceSites();
        if (profile.BerryBushes == 0 && profile.IronVeins == 0)
            return sites;
        var grid = profile.Grid;
        ulong seed = new RandomStream(profile.Seed, "resources.v1").Next();
        var anchors = PoissonDisk.Sample(grid, seed, 14, threads, blockSize, token);
        int sea = profile.Terrain.SeaLevelMeters;
        int range = profile.Terrain.MaximumMeters - sea;
        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
            {
                if (anchors[x, y] == 0 || !Dry(x, y))
                    continue;
                if (!High(x, y))
                {
                    if (profile.BerryBushes != 0 && terrain.Biomes.Types[x, y] is not (1 or 4) && terrain.Climate.Humidity[x, y] >= 35)
                        sites.bushes.Add(new(FormattableString.Invariant($"berry-{x}-{y}"), Berry, x, y, Heading.North));
                    continue;
                }
                if (profile.IronVeins == 0)
                    continue;
                ulong choice = new RandomStream(seed, "vein-axis.v1", (ulong)grid.Index(x, y)).Next();
                var axis = choice % 2 == 0 ? Heading.North : Heading.East;
                var vein = new WorldEntity(FormattableString.Invariant($"iron-{x}-{y}"), Iron, x, y, axis);
                if (Suitable(vein.Area))
                    sites.veins.Add(vein);
            }
        }
        return sites;

        bool Dry(int x, int y) => terrain.Biomes.Types[x, y] != 0 && terrain.Rivers.Footprint[x, y] == 0;

        bool High(int x, int y) => (terrain.Relief.Elevation[x, y] - sea) * 100 >= 15 * range;

        bool Suitable(TileArea area)
        {
            if (!area.Fits(grid))
                return false;
            for (int y = area.Y; y < area.Bottom; y++)
                for (int x = area.X; x < area.Right; x++)
                    if (!Dry(x, y) || !High(x, y))
                        return false;
            return true;
        }
    }

    internal void Place(WorldProfile profile, Layer<byte> blocked, EntityStore store, CancellationToken token)
    {
        Select(bushes, profile.BerryBushes, "berryBushes");
        Select(veins, profile.IronVeins, "ironVeins");

        // A partial Fisher-Yates shuffle samples the entire world without replacement.
        void Select(List<WorldEntity> candidates, int? quota, string field)
        {
            var random = new RandomStream(profile.Seed, $"resources.{field}.v1");
            int placed = 0;
            for (int i = 0; i < candidates.Count && placed != quota; i++)
            {
                token.ThrowIfCancellationRequested();
                int j = i + (int)(random.Next() % (uint)(candidates.Count - i));
                (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
                if (VegetationMask.TryPlace(candidates[i], store, blocked))
                    placed++;
            }
            if (placed < quota)
                throw new ArgumentException($"Resources: {field} quota {quota}, {placed} sites available.", field);
        }
    }
}
