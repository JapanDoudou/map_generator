using System;
using System.Collections.Generic;
using System.Threading;

namespace MapGenerator.Core;

internal static class NaturalSites
{
    internal const int CitySide = 8;
    internal const int VillageSide = 4;

    // One scan per kind and continent. Rank K valid footprints in O(K log K).
    internal static List<Settlement> Place(WorldProfile profile, NaturalTerrain terrain, Layer<int> land, CancellationToken token)
    {
        var grid = profile.Grid;
        var filter = new SiteFilter(grid, (x, y) =>
        {
            if (land[x, y] == 0)
                return SiteIssue.Water;
            return terrain.Frontiers.Reserved(x, y) ? SiteIssue.Reserved : SiteIssue.None;
        }, token);
        var sites = new List<Settlement>();
        var reservations = new List<ScoredSite>();
        int cities = 0, villages = 0;
        for (int id = 1; id <= terrain.Relief.Land.Count; id++)
        {
            token.ThrowIfCancellationRequested();
            var range = profile.VillagesFor(id);
            ulong draw = new RandomStream(profile.Seed, "villages.count.v1", (ulong)id).Next();
            int count = range.Min + (int)(draw % ((ulong)range.Max - (ulong)range.Min + 1));
            if (count > grid.Count / (VillageSide * VillageSide))
                throw Failure(id, SettlementKind.Village, count, 0);
            Reserve(id, SettlementKind.City, profile.CitiesPerContinent, profile.City?.Side ?? CitySide, ref cities);
            Reserve(id, SettlementKind.Village, count, VillageSide, ref villages);
        }
        return sites;

        void Reserve(int id, SettlementKind kind, int count, int size, ref int number)
        {
            if (count == 0)
                return;
            var options = new List<ScoredSite>();
            var elevations = terrain.Relief.Elevation;
            // Keep a free ring so every reservation can be bypassed along dry ground.
            for (int y = 1; y < grid.Height - size; y += 2)
            {
                token.ThrowIfCancellationRequested();
                for (int x = 1; x < grid.Width - size; x += 2)
                {
                    if (land[x, y] != id || filter.Obstacles.Count(new(x - 1, y - 1, size + 2, size + 2)) != 0)
                        continue;
                    int cx = x + size / 2, cy = y + size / 2;
                    int height = elevations[cx, cy];
                    int rise = Math.Abs(height - elevations[x, y]) + Math.Abs(height - elevations[x + size - 1, y])
                        + Math.Abs(height - elevations[x, y + size - 1]) + Math.Abs(height - elevations[x + size - 1, y + size - 1]);
                    int score = 10 * Math.Min(filter.Obstacles.Distance(cx, cy), size * 2) - rise;
                    options.Add(new(new(x, y, size, size), score));
                }
            }
            int remaining = count;
            int gap = Math.Max(2, Math.Min(grid.Width, grid.Height) / 16);
            var ordered = new List<ScoredSite>(SiteRanking.Ordered(options));
            while (true)
            {
                foreach (var option in ordered)
                {
                    token.ThrowIfCancellationRequested();
                    if (!SiteRanking.CanAdd(reservations, option, gap))
                        continue;
                    var gates = GateFinder.Find(filter, option.Area, 1, 1);
                    sites.Add(new(kind, ++number, option.Area, gates, option.Score));
                    reservations.Add(option);
                    if (--remaining == 0)
                        return;
                }
                if (gap == 2)
                    throw Failure(id, kind, count, count - remaining);
                gap = Math.Max(2, gap / 2);
            }
        }
    }

    private static ArgumentException Failure(int id, SettlementKind kind, int settlements, int found)
    {
        string type = kind == SettlementKind.City ? "villes" : "villages";
        return new($"Continent {id} · {found}/{settlements} {type} sur sol sec.", nameof(settlements));
    }
}
