using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace MapGenerator.Core;

public sealed record NetworkOptions(int Threads = 0, int Neighbors = int.MaxValue,
    int Width = 1, double Turn = 0, CrossingRules? Crossings = null, bool PreferFacing = false);
public sealed record RoadPair(int A, int B, GateRoute? Route);

public static class PairSearch
{
    public static IReadOnlyList<RoadPair> Evaluate(RoadGrid grid, IReadOnlyList<RoadAccess[]> sites,
        NetworkOptions options, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(options.Neighbors);
        int n = sites.Count;
        var components = new Components(n);
        var results = new Dictionary<(int A, int B), RoadPair>();
        double Distance(int a, int b)
        {
            if (sites[a].Length == 0 || sites[b].Length == 0)
                return double.PositiveInfinity;
            var p = sites[a][0].Point;
            var q = sites[b][0].Point;
            double x = p.X - q.X, y = p.Y - q.Y;
            return x * x + y * y;
        }

        int[] ids = Enumerable.Range(0, n).ToArray();
        var neighbors = ids.Select(a => ids.Where(b => b != a).OrderBy(b => Distance(a, b)).ToArray()).ToArray();
        for (int first = 0; first < n - 1 && components.Count > 1;)
        {
            int last = first + Math.Min(options.Neighbors, n - 1 - first);
            var batch = ids.SelectMany(a => neighbors[a][first..last]
                    .Select(b => a < b ? (a, b) : (b, a)))
                .Distinct().Where(key => !results.ContainsKey(key)).ToArray();
            first = last;
            if (batch.Length == 0)
                continue;
            var pairs = new RoadPair[batch.Length];
            void Compute(int i, CancellationToken ct)
            {
                var (a, b) = batch[i];
                GateRoute? Connect(RoadAccess[] from, RoadAccess[] to) =>
                    GateRouter.Connect(grid, from, to, options.Turn, ct, options.Width, options.Crossings);
                var from = sites[a];
                var to = sites[b];
                GateRoute? route = null;
                if (options.PreferFacing && from.Length > 0 && to.Length > 0)
                {
                    var firstChoice = Facing(from, to[0].Point);
                    var lastChoice = Facing(to, from[0].Point);
                    if (firstChoice.Length != from.Length || lastChoice.Length != to.Length)
                        route = Connect(firstChoice, lastChoice);
                }
                pairs[i] = new(a, b, route ?? Connect(from, to));
            }
            GenerationScheduler.Run([new("pairs", [], batch.Length, Compute)], options.Threads, token);
            foreach (var pair in pairs)
            {
                results.Add((pair.A, pair.B), pair);
                if (pair.Route != null)
                    components.Join(pair.A, pair.B);
            }
        }
        return results.Values.OrderBy(p => p.A).ThenBy(p => p.B).ToArray();
    }

    private static RoadAccess[] Facing(RoadAccess[] options, RoadPoint destination)
    {
        if (options.Length <= 1)
            return options;
        var preferred = options.Where(access =>
        {
            int dx = destination.X - access.Point.X, dy = destination.Y - access.Point.Y;
            if (Math.Abs(dx) > Math.Abs(dy))
                return access.Gate.Direction == (dx > 0 ? Heading.East : Heading.West);
            return access.Gate.Direction == (dy > 0 ? Heading.South : Heading.North);
        }).ToArray();
        return preferred.Length == 0 ? options : preferred;
    }
}
