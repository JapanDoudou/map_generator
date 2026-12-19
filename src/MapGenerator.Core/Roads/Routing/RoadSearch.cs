using System;
using System.Collections.Generic;
using System.Threading;

namespace MapGenerator.Core;

public readonly record struct RoadPoint(int X, int Y);
public sealed record RoadPath(IReadOnlyList<RoadPoint> Axis, double Cost, IReadOnlyList<RiverCrossing> Crossings);

public static class RoadSearch
{
    private readonly record struct State(RoadPoint Point, int Direction);
    private static readonly (int X, int Y)[] Steps =
        [(1, 0), (0, 1), (-1, 0), (0, -1), (1, 1), (-1, 1), (-1, -1), (1, -1)];

    public static RoadPath? Find(RoadGrid grid, RoadPoint start, RoadPoint end,
        double turn = 0, CancellationToken token = default, int width = 1, CrossingRules? crossings = null)
    {
        token.ThrowIfCancellationRequested();
        if (turn < 0 || !double.IsFinite(turn))
            throw new ArgumentOutOfRangeException(nameof(turn));
        var surface = new RoadSurface(grid, width);
        var finder = crossings == null ? null : new CrossingFinder(grid, surface, crossings);
        if (!surface.Open(start) || !surface.Open(end))
            return null;

        var queue = new PriorityQueue<(State State, double Cost), (double Estimate, long Order)>();
        var best = new Dictionary<State, (double Cost, State Previous, RiverCrossing? Crossing)>();
        long order = 0;
        void Offer(State next, double cost, State previous, RiverCrossing? crossing = null)
        {
            // Without a turn penalty all arrivals have the same continuation cost.
            if (turn == 0 && next.Direction >= 0)
                next = new(next.Point, 0);
            if (best.TryGetValue(next, out var old) && old.Cost <= cost)
                return;
            best[next] = (cost, previous, crossing);
            double dx = next.Point.X - end.X, dy = next.Point.Y - end.Y;
            queue.Enqueue((next, cost), (cost + grid.Minimum * Math.Sqrt(dx * dx + dy * dy), order++));
        }

        Offer(new(start, -1), 0, default);
        while (queue.TryDequeue(out var entry, out _))
        {
            token.ThrowIfCancellationRequested();
            var (current, cost) = entry;
            if (cost > best[current].Cost)
                continue;
            if (current.Point == end)
            {
                var axis = new List<RoadPoint>();
                var works = new List<RiverCrossing>();
                while (current.Direction >= 0)
                {
                    axis.Add(current.Point);
                    if (best[current].Crossing is { } crossing)
                        works.Add(crossing);
                    current = best[current].Previous;
                }
                axis.Add(start);
                axis.Reverse();
                works.Reverse();
                return new(axis, cost, works);
            }

            var (x, y) = current.Point;
            for (int d = 0; d < Steps.Length; d++)
            {
                var (dx, dy) = Steps[d];
                int nx = x + dx, ny = y + dy;
                bool diagonal = d >= 4;
                double bend = current.Direction < 0 || current.Direction == d ? 0 : turn;
                if (!surface.CanStep(current.Point, new(nx, ny)))
                {
                    if (!diagonal && finder?.Find(current.Point, dx, dy) is { } link)
                        Offer(new(link.End, d), cost + link.Cost + bend, current, link);
                    continue;
                }
                double step = grid[nx, ny] * (diagonal ? Math.Sqrt(2) : 1);
                Offer(new(new(nx, ny), d), cost + step + bend, current);
            }
        }
        return null;
    }
}
