using System.IO;
using System.Text;
using MapGenerator.Core;

internal static class TerrainPreview
{
    internal static void Save(NaturalTerrain terrain, TerrainSettings settings, string prefix)
    {
        var climate = TerrainPalette.RenderClimate(terrain);
        SaveClimate("temperature", climate.Temperature);
        SaveClimate("humidity", climate.Humidity);
        SaveClimate("forest", climate.Forest);
        SaveClimate("biomes", TerrainPalette.RenderBiomes(terrain));

        void SaveClimate(string layer, byte[] pixels)
        {
            var size = terrain.Relief.Elevation.Grid;
            using var file = new BinaryWriter(File.Create($"{prefix}.{layer}.ppm"));
            file.Write(Encoding.ASCII.GetBytes($"P6\n{size.Width} {size.Height}\n255\n"));
            file.Write(pixels);
        }

        var heights = terrain.Relief.Elevation;
        var grid = heights.Grid;
        using var colors = new BinaryWriter(File.Create(prefix + ".ppm"));
        using var altitude = new BinaryWriter(File.Create(prefix + ".pgm"));
        colors.Write(Encoding.ASCII.GetBytes($"P6\n{grid.Width} {grid.Height}\n255\n"));
        altitude.Write(Encoding.ASCII.GetBytes($"P5\n{grid.Width} {grid.Height}\n65535\n"));
        colors.Write(TerrainPalette.RenderNatural(terrain, settings));
        for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
            {
                int encoded = heights[x, y] - short.MinValue;
                altitude.Write((byte)(encoded >> 8));
                altitude.Write((byte)encoded);
            }
    }
}
