using System;
using System.Collections.Generic;
using System.Linq;

namespace MapGenerator.Core;

public static class NetworkLoops
{
    public static IReadOnlyList<RoadPair> Add(RoadForest tree, IEnumerable<RoadPair> candidates, double threshold)
    {
        if (threshold < 1 || !double.IsFinite(threshold))
            throw new ArgumentOutOfRangeException(nameof(threshold));
        var links = tree.Links.ToList();
        var used = links.Select(p => (p.A, p.B)).ToHashSet();
        foreach (var edge in Kruskal.Feasible(candidates))
        {
            if (!used.Add((edge.A, edge.B)))
                continue;
            double distance = Distance(links, edge.A, edge.B);
            if (double.IsFinite(distance) && distance >= threshold * edge.Route!.Cost)
                links.Add(edge);
        }
        return links;
    }

    private static double Distance(List<RoadPair> links, int start, int target)
    {
        var queue = new PriorityQueue<int, double>();
        var seen = new HashSet<int>();
        queue.Enqueue(start, 0);
        while (queue.TryDequeue(out int node, out double cost))
        {
            if (node == target)
                return cost;
            if (!seen.Add(node))
                continue;
            foreach (var edge in links)
            {
                if (node != edge.A && node != edge.B)
                    continue;
                int next = node == edge.A ? edge.B : edge.A;
                queue.Enqueue(next, cost + edge.Route!.Cost);
            }
        }
        return double.PositiveInfinity;
    }
}
