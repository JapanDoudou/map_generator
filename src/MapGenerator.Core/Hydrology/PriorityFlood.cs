using System;
using System.Collections.Generic;
using System.Threading;

namespace MapGenerator.Core;

public static class PriorityFlood
{
    // O(N log N) time, O(N) space. Heights and water levels are in meters.
    public static DrainageMap Compute(Layer<short> elevation, short seaLevelMeters,
        ReadOnlySpan<(int X, int Y)> lakes = default, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        var grid = elevation.Grid;
        var map = new DrainageMap(grid);
        var queue = new Queue<int>();
        MarkOcean(elevation, seaLevelMeters, map, queue, token);
        var frontier = new PriorityQueue<int, (short Level, int Index)>();
        for (int i = 0; i < grid.Count; i++)
        {
            token.ThrowIfCancellationRequested();
            int x = i % grid.Width, y = i / grid.Width;
            if (elevation[x, y] > seaLevelMeters)
                continue;
            if (!map.IsOcean(x, y))
                map.Kind[x, y] = DrainageMap.Lake;
            map.Surface[x, y] = seaLevelMeters;
            queue.Enqueue(i);
        }
        if (queue.Count == 0)
            throw new ArgumentException($"Drainage: no water outlet at sea level {seaLevelMeters} m.", nameof(elevation));

        // All water outlets share the lowest level. Process them before the heap.
        while (queue.TryDequeue(out int outlet))
            Expand(outlet, seaLevelMeters);
        while (frontier.TryDequeue(out int index, out var priority))
            Expand(index, priority.Level);
        foreach (var (x, y) in lakes)
        {
            token.ThrowIfCancellationRequested();
            int start = grid.Index(x, y);
            if (map.IsLake(x, y))
                continue;
            if (map.IsOcean(x, y) || elevation[x, y] >= map.Surface[x, y])
                throw new ArgumentException($"Drainage: ({x},{y}) is not inside a depression.", nameof(lakes));
            RetainLake(start, elevation, map, queue, token);
        }
        return map;

        void Expand(int index, short level)
        {
            token.ThrowIfCancellationRequested();
            int x = index % grid.Width, y = index / grid.Width;
            for (int j = Math.Max(0, y - 1); j <= Math.Min(y + 1, grid.Height - 1); j++)
                for (int i = Math.Max(0, x - 1); i <= Math.Min(x + 1, grid.Width - 1); i++)
                {
                    if (map.Kind[i, j] != 0)
                        continue;
                    // The lowest reachable spill level is final on first discovery.
                    short next = Math.Max(level, elevation[i, j]);
                    map.Kind[i, j] = DrainageMap.Dry;
                    map.Surface[i, j] = next;
                    int neighbor = grid.Index(i, j);
                    frontier.Enqueue(neighbor, (next, neighbor));
                }
        }
    }

    private static void MarkOcean(Layer<short> elevation, short sea, DrainageMap map, Queue<int> queue, CancellationToken token)
    {
        var grid = elevation.Grid;
        for (int x = 0; x < grid.Width; x++)
        {
            Visit(x, 0);
            Visit(x, grid.Height - 1);
        }
        for (int y = 0; y < grid.Height; y++)
        {
            Visit(0, y);
            Visit(grid.Width - 1, y);
        }
        while (queue.TryDequeue(out int index))
        {
            int x = index % grid.Width, y = index / grid.Width;
            Visit(x - 1, y);
            Visit(x + 1, y);
            Visit(x, y - 1);
            Visit(x, y + 1);
        }

        void Visit(int x, int y)
        {
            token.ThrowIfCancellationRequested();
            if ((uint)x >= grid.Width || (uint)y >= grid.Height || map.IsOcean(x, y) || elevation[x, y] > sea)
                return;
            map.Kind[x, y] = DrainageMap.Ocean;
            queue.Enqueue(grid.Index(x, y));
        }
    }

    private static void RetainLake(int start, Layer<short> elevation, DrainageMap map, Queue<int> queue, CancellationToken token)
    {
        var grid = elevation.Grid;
        short level = map.Surface[start % grid.Width, start / grid.Width];
        map.Kind[start % grid.Width, start / grid.Width] = DrainageMap.Lake;
        queue.Enqueue(start);
        while (queue.TryDequeue(out int index))
        {
            token.ThrowIfCancellationRequested();
            int x = index % grid.Width, y = index / grid.Width;
            for (int j = Math.Max(0, y - 1); j <= Math.Min(y + 1, grid.Height - 1); j++)
                for (int i = Math.Max(0, x - 1); i <= Math.Min(x + 1, grid.Width - 1); i++)
                {
                    if (map.Kind[i, j] != DrainageMap.Dry || map.Surface[i, j] != level || elevation[i, j] >= level)
                        continue;
                    map.Kind[i, j] = DrainageMap.Lake;
                    queue.Enqueue(grid.Index(i, j));
                }
        }
    }
}
