using System;
using System.Collections.Generic;
using System.Threading;

namespace MapGenerator.Core;

public static class FlowDirections
{
    public const int Outlet = -1;
    private const int Unresolved = -2;

    // Row-major destination indices. Classic D8 takes O(N) time and space.
    public static Layer<int> Compute(DrainageMap water, CancellationToken token = default)
        => Compute(water, 0, 0, token);

    internal static Layer<int> Compute(DrainageMap water, ulong seed, int intensity, CancellationToken token)
    {
        PerlinNoise? bends = intensity == 0 ? null : new(new RandomStream(seed, "river.bends.v1").Next());
        token.ThrowIfCancellationRequested();
        var surface = water.Surface;
        var grid = surface.Grid;
        var downstream = new Layer<int>(grid);
        var queue = new int[grid.Count];
        int tail = 0;
        for (int index = 0; index < grid.Count; index++)
        {
            token.ThrowIfCancellationRequested();
            int x = index % grid.Width, y = index / grid.Width;
            bool outlet = water.IsOcean(x, y) || water.IsLake(x, y);
            int next = outlet ? Outlet : SteepestDescent(surface, x, y, bends, intensity);
            downstream[x, y] = next;
            if (next != Unresolved)
                queue[tail++] = index;
        }

        // Exits cost zero. Positive tile costs keep plateau links acyclic.
        // Variable costs use a heap only for flat cells, O(N + P log P).
        var frontier = new PriorityQueue<int, (long Cost, int Index)>();
        for (int head = 0; head < tail; head++)
            Expand(queue[head], 0);
        while (frontier.TryDequeue(out int cell, out var priority))
            Expand(cell, priority.Cost);
        ReportSink(downstream, token);
        return downstream;

        void Expand(int index, long cost)
        {
            token.ThrowIfCancellationRequested();
            int x = index % grid.Width, y = index / grid.Width;
            for (int j = Math.Max(0, y - 1); j <= Math.Min(y + 1, grid.Height - 1); j++)
                for (int i = Math.Max(0, x - 1); i <= Math.Min(x + 1, grid.Width - 1); i++)
                {
                    if (downstream[i, j] != Unresolved || surface[i, j] != surface[x, y])
                        continue;
                    downstream[i, j] = index;
                    int neighbor = grid.Index(i, j);
                    if (bends == null)
                        queue[tail++] = neighbor;
                    else
                    {
                        // Entry cost is independent of the predecessor, so first discovery is final.
                        long delay = Math.Max(1, 100 + (long)(intensity * 2 * bends.Sample(i / 4.5, j / 4.5)));
                        frontier.Enqueue(neighbor, (cost + delay, neighbor));
                    }
                }
        }
    }

    private static int SteepestDescent(Layer<short> surface, int x, int y, PerlinNoise? bends, int intensity)
    {
        var grid = surface.Grid;
        int next = Unresolved;
        double best = 0;
        // Nearby cells share a directional bias. Only descending edges compete.
        double east = 0, south = 0;
        if (bends != null)
        {
            east = bends.Sample(x / 6.5, y / 6.5) * intensity / 14;
            south = bends.Sample(x / 6.5 + 73.5, y / 6.5 + 91.5) * intensity / 14;
        }
        for (int j = Math.Max(0, y - 1); j <= Math.Min(y + 1, grid.Height - 1); j++)
            for (int i = Math.Max(0, x - 1); i <= Math.Min(x + 1, grid.Width - 1); i++)
            {
                long drop = surface[x, y] - surface[i, j];
                if (drop <= 0)
                    continue;
                // Twice the squared slope in tile units. Reading order resolves ties.
                bool axial = i == x || j == y;
                double score = drop * drop * (axial ? 2 : 1);
                if (bends != null)
                {
                    double projection = east * (i - x) + south * (j - y);
                    score *= Math.Exp(axial ? projection : projection / Math.Sqrt(2));
                }
                if (score <= best)
                    continue;
                best = score;
                next = grid.Index(i, j);
            }
        return next;
    }

    private static void ReportSink(Layer<int> downstream, CancellationToken token)
    {
        var grid = downstream.Grid;
        for (int index = 0; index < grid.Count; index++)
        {
            token.ThrowIfCancellationRequested();
            int x = index % grid.Width, y = index / grid.Width;
            if (downstream[x, y] == Unresolved)
                throw new ArgumentException($"Flow: no drainage outlet for plateau at ({x},{y}).");
        }
    }
}
