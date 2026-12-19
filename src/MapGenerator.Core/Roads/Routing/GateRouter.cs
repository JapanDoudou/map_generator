using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace MapGenerator.Core;

public sealed record RoadAccess(Gate Gate, double InternalCost)
{
    public RoadPoint Point => new(Gate.X, Gate.Y);
}

public sealed record GateRoute(RoadAccess From, RoadAccess To, RoadPath Path)
{
    public double Cost => From.InternalCost + Path.Cost + To.InternalCost;
}

public static class GateRouter
{
    public static GateRoute? Connect(RoadGrid grid, IReadOnlyList<RoadAccess> starts,
        IReadOnlyList<RoadAccess> ends, double turn = 0, CancellationToken token = default, int width = 1, CrossingRules? crossings = null)
    {
        foreach (var access in starts.Concat(ends))
            Validate(access);

        static void Validate(RoadAccess access)
        {
            if (!double.IsFinite(access.InternalCost) || access.InternalCost < 0)
                throw new ArgumentOutOfRangeException(nameof(access));
        }

        // Order by an optimistic total so expensive pairs can be skipped safely.
        var pairs = from a in starts
                    from b in ends
                    let dx = (double)a.Point.X - b.Point.X
                    let dy = (double)a.Point.Y - b.Point.Y
                    let bound = a.InternalCost + b.InternalCost + grid.Minimum * Math.Sqrt(dx * dx + dy * dy)
                    orderby bound
                    select (a, b, bound);

        GateRoute? best = null;
        foreach (var (a, b, bound) in pairs)
        {
            token.ThrowIfCancellationRequested();
            if (best != null && bound >= best.Cost)
                break;
            if (a.Gate.Width < width || b.Gate.Width < width)
                continue;
            var path = RoadSearch.Find(grid, a.Point, b.Point, turn, token, width, crossings);
            if (path == null)
                continue;
            var candidate = new GateRoute(a, b, path);
            if (best == null || candidate.Cost < best.Cost)
                best = candidate;
        }
        return best;
    }
}
