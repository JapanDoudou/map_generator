using System;
using System.Threading;

namespace MapGenerator.Core;

public static class FlowDirections
{
    public const int Outlet = -1;
    private const int Unresolved = -2;

    // Row-major destination indices. O(N) time and space, each cell enters the queue once.
    public static Layer<int> Compute(DrainageMap water, CancellationToken token = default)
    {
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
            int next = outlet ? Outlet : SteepestDescent(surface, x, y);
            downstream[x, y] = next;
            if (next != Unresolved)
                queue[tail++] = index;
        }

        // Equal-height links always lead to an earlier breadth-first wave.
        for (int head = 0; head < tail; head++)
        {
            token.ThrowIfCancellationRequested();
            int index = queue[head];
            int x = index % grid.Width, y = index / grid.Width;
            for (int j = Math.Max(0, y - 1); j <= Math.Min(y + 1, grid.Height - 1); j++)
                for (int i = Math.Max(0, x - 1); i <= Math.Min(x + 1, grid.Width - 1); i++)
                {
                    if (downstream[i, j] != Unresolved || surface[i, j] != surface[x, y])
                        continue;
                    downstream[i, j] = index;
                    queue[tail++] = grid.Index(i, j);
                }
        }
        if (tail < grid.Count)
            ReportSink(downstream, token);
        return downstream;
    }

    private static int SteepestDescent(Layer<short> surface, int x, int y)
    {
        var grid = surface.Grid;
        int next = Unresolved;
        long best = 0;
        for (int j = Math.Max(0, y - 1); j <= Math.Min(y + 1, grid.Height - 1); j++)
            for (int i = Math.Max(0, x - 1); i <= Math.Min(x + 1, grid.Width - 1); i++)
            {
                long drop = surface[x, y] - surface[i, j];
                if (drop <= 0)
                    continue;
                // Twice the squared slope in tile units. Reading order resolves ties.
                long score = drop * drop * (i == x || j == y ? 2 : 1);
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
