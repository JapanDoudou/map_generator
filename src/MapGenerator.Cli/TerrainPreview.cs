using System.IO;
using System.Text;
using MapGenerator.Core;

internal static class TerrainPreview
{
    internal static void Save(NaturalTerrain terrain, TerrainSettings settings, string prefix)
    {
        var heights = terrain.Relief.Elevation;
        var grid = heights.Grid;
        using var colors = new BinaryWriter(File.Create(prefix + ".ppm"));
        using var altitude = new BinaryWriter(File.Create(prefix + ".pgm"));
        colors.Write(Encoding.ASCII.GetBytes($"P6\n{grid.Width} {grid.Height}\n255\n"));
        altitude.Write(Encoding.ASCII.GetBytes($"P5\n{grid.Width} {grid.Height}\n65535\n"));
        colors.Write(TerrainPalette.RenderDrained(terrain.Relief, settings, terrain.Water));
        for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
            {
                int encoded = heights[x, y] - short.MinValue;
                altitude.Write((byte)(encoded >> 8));
                altitude.Write((byte)encoded);
            }
    }
}
