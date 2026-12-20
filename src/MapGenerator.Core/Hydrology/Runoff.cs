using System;
using System.Threading;

namespace MapGenerator.Core;

public sealed record RunoffMap(Layer<long> Discharge, Layer<byte> Sources);

public static class Runoff
{
    // One topological pass, O(N) time and space. Each dry tile contributes once.
    public static RunoffMap Compute(Layer<int> downstream, Layer<short> elevation, short seaLevelMeters,
        int minimumBasinTiles = HydrologySettings.DefaultBasin, int minimumHeightMeters = HydrologySettings.DefaultHeight,
        Layer<ushort>? rainfall = null, ushort uniformRainfall = HydrologySettings.DefaultRain, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(minimumBasinTiles);
        ArgumentOutOfRangeException.ThrowIfNegative(minimumHeightMeters);
        var grid = downstream.Grid;
        if (grid != elevation.Grid || (rainfall != null && grid != rainfall.Grid))
            throw new ArgumentException("Runoff: incompatible layer dimensions.");

        var incoming = CountTributaries(downstream, token);
        var discharge = new Layer<long>(grid);
        var sources = new Layer<byte>(grid);
        var basin = new int[grid.Count];
        var fed = new bool[grid.Count];
        var queue = new int[grid.Count];
        int tail = 0;
        for (int i = 0; i < grid.Count; i++)
        {
            token.ThrowIfCancellationRequested();
            if (incoming[i] == 0)
                queue[tail++] = i;
        }
        for (int head = 0; head < tail; head++)
        {
            token.ThrowIfCancellationRequested();
            int index = queue[head];
            int x = index % grid.Width, y = index / grid.Width;
            int next = downstream[x, y];
            if (next == FlowDirections.Outlet)
                continue;
            basin[index]++;
            discharge[x, y] += rainfall?[x, y] ?? uniformRainfall;
            bool high = elevation[x, y] - seaLevelMeters >= minimumHeightMeters;
            if (!fed[index] && high && basin[index] >= minimumBasinTiles && discharge[x, y] > 0)
            {
                sources[x, y] = 1;
                fed[index] = true;
            }
            basin[next] += basin[index];
            discharge[next % grid.Width, next / grid.Width] += discharge[x, y];
            fed[next] |= fed[index];
            if (--incoming[next] == 0)
                queue[tail++] = next;
        }
        if (tail != grid.Count)
        {
            int index = Array.FindIndex(incoming, count => count > 0);
            throw new ArgumentException($"Runoff: cycle at ({index % grid.Width},{index / grid.Width}).", nameof(downstream));
        }
        return new(discharge, sources);
    }

    private static byte[] CountTributaries(Layer<int> downstream, CancellationToken token)
    {
        var grid = downstream.Grid;
        var incoming = new byte[grid.Count];
        for (int index = 0; index < grid.Count; index++)
        {
            token.ThrowIfCancellationRequested();
            int x = index % grid.Width, y = index / grid.Width;
            int next = downstream[x, y];
            if (next == FlowDirections.Outlet)
                continue;
            if ((uint)next >= grid.Count || Math.Max(Math.Abs(x - next % grid.Width), Math.Abs(y - next / grid.Width)) != 1)
                throw new ArgumentException($"Runoff: invalid destination {next} at ({x},{y}).", nameof(downstream));
            incoming[next]++;
        }
        return incoming;
    }
}
