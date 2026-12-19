using System;
using System.IO;
using System.Text;
using MapGenerator.Core;

internal static class TerrainPreview
{
    private static readonly (double Height, int Color)[] Stops =
    [
        (-1,0x102943),(-0.55,0x185377),(-0.18,0x258ba0),(-0.04,0x60bfbf),(0,0x9addce),
        (0.001,0xf3dba0),(0.035,0xc0c97a),(0.12,0x62965a),(0.23,0x346951),
        (0.35,0x7d9457),(0.48,0xb7a675),(0.62,0x997861),(0.76,0x796c67),
        (0.87,0xd3cfc5),(1,0xffffff)
    ];

    internal static void Save(Heightmap map, TerrainSettings settings, string prefix)
    {
        var heights = map.Elevation;
        var grid = heights.Grid;
        using var colors = new BinaryWriter(File.Create(prefix + ".ppm"));
        using var altitude = new BinaryWriter(File.Create(prefix + ".pgm"));
        colors.Write(Encoding.ASCII.GetBytes($"P6\n{grid.Width} {grid.Height}\n255\n"));
        altitude.Write(Encoding.ASCII.GetBytes($"P5\n{grid.Width} {grid.Height}\n65535\n"));
        for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
            {
                int encoded = heights[x, y] - short.MinValue;
                altitude.Write((byte)(encoded >> 8));
                altitude.Write((byte)encoded);
                int relative = heights[x, y] - settings.SeaLevelMeters;
                int range = relative > 0 ? settings.MaximumMeters - settings.SeaLevelMeters : settings.SeaLevelMeters - settings.MinimumMeters;
                double level = (double)relative / range;
                double slope = heights[Math.Min(x + 1, grid.Width - 1), y] - heights[Math.Max(0, x - 1), y]
                    + heights[x, Math.Min(y + 1, grid.Height - 1)] - heights[x, Math.Max(0, y - 1)];
                double shade = relative > 0 ? 1 + 0.38 * Math.Tanh(slope / 240) : 1;
                WriteColor(colors, level, shade);
            }
    }

    private static void WriteColor(BinaryWriter output, double level, double shade)
    {
        int upper = 1;
        while (Stops[upper].Height < level)
            upper++;
        var low = Stops[upper - 1];
        var high = Stops[upper];
        double t = (level - low.Height) / (high.Height - low.Height);
        for (int shift = 16; shift >= 0; shift -= 8)
        {
            double channel = double.Lerp((low.Color >> shift) & 255, (high.Color >> shift) & 255, t);
            output.Write((byte)Math.Clamp(channel * shade, 0, 255));
        }
    }
}
