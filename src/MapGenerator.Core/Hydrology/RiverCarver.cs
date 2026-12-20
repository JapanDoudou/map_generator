using System;
using System.Collections.Generic;
using System.Threading;

namespace MapGenerator.Core;

// Width is the nominal diameter along each axis. Footprint includes the banks.
public sealed record RiverMap(Layer<short> Bed, Layer<byte> Width, Layer<byte> Footprint);

public static class RiverCarver
{
    // O(N + L * W²), for N tiles, L channel cells and maximum width W.
    public static RiverMap Carve(Heightmap relief, Layer<int> downstream, RunoffMap runoff,
        HydrologySettings settings, short seaLevelMeters, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        settings.Validate();
        var grid = relief.Elevation.Grid;
        if (grid != relief.Land.Regions.Grid || grid != downstream.Grid || grid != runoff.Sources.Grid || grid != runoff.Discharge.Grid)
            throw new ArgumentException("Rivers: incompatible layer dimensions.");
        var rivers = new RiverMap(new(grid), new(grid), new(grid));
        var incoming = new byte[grid.Count];
        int length = 0;
        for (int i = 0; i < grid.Count; i++)
        {
            token.ThrowIfCancellationRequested();
            if (runoff.Sources[i % grid.Width, i / grid.Width] != 0)
                Trace(i);
        }
        Incise(relief.Elevation, rivers, downstream, incoming, length, settings, seaLevelMeters, token);
        return rivers;

        void Trace(int index)
        {
            while (true)
            {
                token.ThrowIfCancellationRequested();
                int x = index % grid.Width, y = index / grid.Width;
                int next = downstream[x, y];
                if (next == FlowDirections.Outlet || rivers.Width[x, y] != 0)
                    return;
                if ((uint)next >= grid.Count || Math.Max(Math.Abs(x - next % grid.Width), Math.Abs(y - next / grid.Width)) != 1)
                    throw new ArgumentException($"Rivers: invalid destination {next} at ({x},{y}).");
                long flow = runoff.Discharge[x, y];
                if (flow <= 0 || relief.Land.Regions[x, y] == 0)
                    throw new ArgumentException($"Rivers: invalid channel at ({x},{y}), discharge {flow}.");
                int radius = (int)Math.Min(settings.MaximumWidthTiles / 2, Math.Sqrt(flow / settings.RiverDischarge));
                rivers.Width[x, y] = (byte)(radius * 2 + 1);
                Widen(rivers, relief.Land.Regions, x, y, radius);
                incoming[next]++;
                length++;
                index = next;
            }
        }
    }

    private static void Widen(RiverMap rivers, Layer<int> regions, int x, int y, int radius)
    {
        var grid = regions.Grid;
        for (int j = Math.Max(0, y - radius); j <= Math.Min(y + radius, grid.Height - 1); j++)
            for (int i = Math.Max(0, x - radius); i <= Math.Min(x + radius, grid.Width - 1); i++)
            {
                int squared = (i - x) * (i - x) + (j - y) * (j - y);
                if (squared <= radius * radius && regions[i, j] == regions[x, y])
                    rivers.Footprint[i, j] = Math.Max(rivers.Footprint[i, j], rivers.Width[x, y]);
            }
    }

    private static void Incise(Layer<short> original, RiverMap rivers, Layer<int> downstream, byte[] incoming,
        int remaining, HydrologySettings settings, short sea, CancellationToken token)
    {
        var grid = original.Grid;
        var ready = new Queue<int>();
        for (int index = 0; index < grid.Count; index++)
        {
            token.ThrowIfCancellationRequested();
            int x = index % grid.Width, y = index / grid.Width;
            int height = original[x, y];
            bool source = rivers.Width[x, y] != 0 && incoming[index] == 0;
            if (source)
                ready.Enqueue(index);
            if (rivers.Footprint[x, y] != 0)
            {
                int floor = sea + 1;
                // Keep qualifying headwaters above the configured source threshold.
                if (source && height - sea >= settings.MinimumHeightMeters)
                    floor = Math.Max(floor, sea + settings.MinimumHeightMeters);
                height = Math.Max(floor, height - settings.BedDepthMeters);
            }
            rivers.Bed[x, y] = (short)height;
        }

        // At a confluence the lowest incoming bed bounds the downstream elevation.
        while (ready.TryDequeue(out int index))
        {
            token.ThrowIfCancellationRequested();
            remaining--;
            int x = index % grid.Width, y = index / grid.Width;
            int next = downstream[x, y];
            int i = next % grid.Width, j = next / grid.Width;
            if (rivers.Width[i, j] == 0)
                continue;
            rivers.Bed[i, j] = Math.Min(rivers.Bed[i, j], rivers.Bed[x, y]);
            if (--incoming[next] == 0)
                ready.Enqueue(next);
        }
        if (remaining > 0)
            throw new ArgumentException($"Rivers: cycle blocking {remaining} channel tiles.", nameof(downstream));
    }
}
