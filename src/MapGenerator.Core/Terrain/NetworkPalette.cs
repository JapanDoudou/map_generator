using System;
using System.Threading;

namespace MapGenerator.Core;

public static class NetworkPalette
{
    // Cartographic outlines and landing markers do not enlarge the physical footprint.
    public static byte[] Render(NaturalTerrain terrain, ReadOnlySpan<byte> natural, CancellationToken token = default)
    {
        var grid = terrain.Relief.Elevation.Grid;
        if (natural.Length != checked(3 * grid.Count))
            throw new ArgumentException("Expected one RGB triplet per tile.", nameof(natural));
        var colors = new byte[natural.Length];
        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
            {
                int i = 3 * grid.Index(x, y);
                colors[i] = (byte)(natural[i] / 2 + 12);
                colors[i + 1] = (byte)(natural[i + 1] / 2 + 21);
                colors[i + 2] = (byte)(natural[i + 2] / 2 + 29);
            }
        }
        foreach (var bridge in terrain.Bridges)
        {
            token.ThrowIfCancellationRequested();
            foreach (var point in bridge.Axis)
                Disk(colors, grid, point, 2, 0x221f23);
            foreach (var point in bridge.Axis)
                Disk(colors, grid, point, 1, 0xffb64b);
            Landing(bridge.Axis[0]);
            Landing(bridge.Axis[^1]);
        }
        return colors;

        void Landing(RoadPoint point)
        {
            Disk(colors, grid, point, 5, 0x221f23);
            Disk(colors, grid, point, 4, 0xffb64b);
            Disk(colors, grid, point, 2, 0xffffff);
        }
    }

    private static void Disk(byte[] colors, Grid grid, RoadPoint point, int radius, int rgb)
    {
        for (int y = Math.Max(0, point.Y - radius); y <= Math.Min(point.Y + radius, grid.Height - 1); y++)
            for (int x = Math.Max(0, point.X - radius); x <= Math.Min(point.X + radius, grid.Width - 1); x++)
            {
                int dx = x - point.X, dy = y - point.Y;
                if (dx * dx + dy * dy > radius * radius)
                    continue;
                int index = 3 * grid.Index(x, y);
                colors[index] = (byte)(rgb >> 16);
                colors[index + 1] = (byte)(rgb >> 8);
                colors[index + 2] = (byte)rgb;
            }
    }
}
