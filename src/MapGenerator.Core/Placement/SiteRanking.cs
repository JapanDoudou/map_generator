using System;
using System.Collections.Generic;
using System.Linq;

namespace MapGenerator.Core;

public readonly record struct ScoredSite(TileArea Area, int Score);

public static class SiteRanking
{
    internal static IEnumerable<ScoredSite> Ordered(IEnumerable<ScoredSite> candidates) =>
        candidates.OrderByDescending(s => s.Score)
            .ThenBy(s => s.Area.Y).ThenBy(s => s.Area.X)
            .ThenBy(s => s.Area.Width).ThenBy(s => s.Area.Height);

    public static bool Compatible(TileArea a, TileArea b, int gap)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(gap);
        return (long)a.Right + gap <= b.X || (long)b.Right + gap <= a.X ||
               (long)a.Bottom + gap <= b.Y || (long)b.Bottom + gap <= a.Y;
    }

    internal static bool CanAdd(List<ScoredSite> selected, ScoredSite candidate, int gap) =>
        selected.TrueForAll(s => Compatible(s.Area, candidate.Area, gap));

    // Greedy selection over prevalidated footprints. The caller checks the resulting quota.
    public static IReadOnlyList<ScoredSite> Reserve(IEnumerable<ScoredSite> candidates, int count, int gap)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfNegative(gap);
        var selected = new List<ScoredSite>();
        foreach (var candidate in Ordered(candidates))
        {
            if (selected.Count == count)
                break;
            if (CanAdd(selected, candidate, gap))
                selected.Add(candidate);
        }
        return selected;
    }
}
