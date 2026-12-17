using System;
using System.Collections.Generic;
using System.Threading;

namespace MapGenerator.Core;

public readonly record struct RoadPoint(int X, int Y);
public sealed record RoadPath(IReadOnlyList<RoadPoint> Axis, double Cost);

public static class RoadSearch
{
    private readonly record struct State(RoadPoint Point, int Direction);
    private static readonly (int X,int Y)[] Steps =
        [(1,0),(0,1),(-1,0),(0,-1),(1,1),(-1,1),(-1,-1),(1,-1)];

    public static RoadPath? Find(RoadGrid grid, RoadPoint start, RoadPoint end,
        double turn = 0, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        if (turn < 0 || !double.IsFinite(turn)) throw new ArgumentOutOfRangeException(nameof(turn));
        bool Open(int x,int y) => (uint)x < grid.Grid.Width && (uint)y < grid.Grid.Height &&
            double.IsFinite(grid[x,y]);
        if (!Open(start.X,start.Y) || !Open(end.X,end.Y)) return null;

        var queue = new PriorityQueue<(State State,double Cost),(double Estimate,long Order)>();
        var best = new Dictionary<State,(double Cost,State Previous)>();
        long order = 0;
        void Offer(State next, double cost, State previous)
        {
            if (best.TryGetValue(next,out var old) && old.Cost <= cost) return;
            best[next] = (cost,previous);
            double dx = next.Point.X-end.X, dy = next.Point.Y-end.Y;
            queue.Enqueue((next,cost),(cost + grid.Minimum*Math.Sqrt(dx*dx+dy*dy), order++));
        }

        Offer(new(start,-1),0,default);
        while (queue.TryDequeue(out var entry,out _))
        {
            token.ThrowIfCancellationRequested();
            var (current,cost) = entry;
            if (cost > best[current].Cost) continue;
            if (current.Point == end)
            {
                var axis = new List<RoadPoint>();
                while (current.Direction >= 0)
                {
                    axis.Add(current.Point);
                    current = best[current].Previous;
                }
                axis.Add(start);
                axis.Reverse();
                return new(axis,cost);
            }

            var (x,y) = current.Point;
            for (int d = 0; d < Steps.Length; d++)
            {
                var (dx,dy) = Steps[d];
                int nx = x+dx, ny = y+dy;
                bool diagonal = d >= 4;
                if (!Open(nx,ny) || diagonal && (!Open(x,ny) || !Open(nx,y))) continue;
                double bend = current.Direction < 0 || current.Direction == d ? 0 : turn;
                double step = grid[nx,ny] * (diagonal ? Math.Sqrt(2) : 1);
                Offer(new(new(nx,ny),d),cost+step+bend,current);
            }
        }
        return null;
    }
}
