using System;
using System.Collections.Generic;
using System.Threading;

namespace MapGenerator.Core;

public sealed record DungeonSite(string Id, TileArea Area, int? CaveNumber)
{
    public RoadPoint Entrance => new(Area.X + Area.Width / 2, Area.Bottom - 1);
    public RoadPoint Approach => new(Entrance.X, Area.Bottom);
}

internal static class DungeonPlanner
{
    private const int SurfaceSide = 11;
    private const int EntranceSide = 3;

    internal static (int CaveCount, IReadOnlyList<DungeonSite> Sites) Reserve(WorldProfile profile,
        NaturalTerrain terrain, Layer<int> dry, CancellationToken token)
    {
        int required = profile.UndergroundDungeons ?? 0;
        int caves = Draw(profile.Caves, required > 0 ? 1 : 0, "caves.count.v1");
        int count = Draw(profile.Dungeons, required, "dungeons.count.v1");
        int underground = profile.UndergroundDungeons ?? Draw(new(0, caves == 0 ? 0 : count), 0, "dungeons.underground.v1");
        var result = new List<DungeonSite>();
        long tiles = (long)SurfaceSide * SurfaceSide * (count - underground) + (long)EntranceSide * EntranceSide * underground;
        if (tiles > dry.Grid.Count)
            throw Failure(count, result.Count, underground);

        var sites = new ExplorationSites(terrain, dry);
        ReserveKind(SurfaceSide, count - underground, "dungeons.surface.v1", false);
        ReserveKind(EntranceSide, underground, "dungeons.entrance.v1", true);
        return (caves, result.AsReadOnly());

        int Draw(CountRange range, int requiredMinimum, string stream)
        {
            int min = Math.Max(range.Min, requiredMinimum);
            return min + (int)(new RandomStream(profile.Seed, stream).Next() % ((ulong)range.Max - (ulong)min + 1));
        }

        void ReserveKind(int side, int quota, string stream, bool below)
        {
            if (quota == 0)
                return;
            foreach (var area in sites.Reserve(side, new(profile.Seed, stream), token))
            {
                int number = result.Count + 1;
                int? cave = below ? 1 + (number - 1) % caves : null;
                result.Add(new(FormattableString.Invariant($"dungeon-{number}"), area, cave));
                if (--quota == 0)
                    return;
            }
            throw Failure(count, result.Count, underground);
        }
    }

    private static ArgumentException Failure(int dungeons, int found, int underground) =>
        new($"Donjons · {found}/{dungeons} emprises sur sol sec, {underground} souterrains demandés.", nameof(dungeons));
}
