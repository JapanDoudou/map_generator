using System;
using System.Collections.Generic;
using System.Linq;

namespace MapGenerator.Core;

public sealed record RoadForest(IReadOnlyList<RoadPair> Links, IReadOnlyList<int[]> Groups);

public static class Kruskal
{
    internal static IOrderedEnumerable<RoadPair> Feasible(IEnumerable<RoadPair> pairs) =>
        pairs.Where(p => p.Route != null).OrderBy(p => p.Route!.Cost).ThenBy(p => p.A).ThenBy(p => p.B);

    public static RoadForest Select(int count, IEnumerable<RoadPair> candidates)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        var components = new Components(count);
        var links = new List<RoadPair>();
        foreach (var pair in Feasible(candidates))
        {
            if ((uint)pair.A >= count || (uint)pair.B >= count || !double.IsFinite(pair.Route!.Cost)
                || pair.Route.Cost < 0)
                throw new ArgumentOutOfRangeException(nameof(candidates));
            if (components.Join(pair.A, pair.B))
                links.Add(pair);
        }
        var groups = Enumerable.Range(0, count).GroupBy(components.Root).Select(g => g.ToArray()).ToArray();
        return new(links, groups);
    }
}
