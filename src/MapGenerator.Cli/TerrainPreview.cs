using System.IO;
using System.Text;
using MapGenerator.Core;

internal static class TerrainPreview
{
    internal static void Save(NaturalTerrain terrain, TerrainSettings settings, NaturalNetwork network, EntityStore entities, string prefix)
    {
        var climate = TerrainPalette.RenderClimate(terrain);
        SaveLayer("temperature", climate.Temperature);
        SaveLayer("humidity", climate.Humidity);
        SaveLayer("forest", climate.Forest);
        SaveLayer("biomes", TerrainPalette.RenderBiomes(terrain));

        void SaveLayer(string layer, byte[] pixels)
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
        var natural = TerrainPalette.RenderNatural(terrain, settings);
        colors.Write(natural);
        SaveLayer("entities", EntityPalette.Render(entities, natural));
        SaveLayer("network", NetworkPalette.Render(terrain, natural, network));
        for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
            {
                int encoded = heights[x, y] - short.MinValue;
                altitude.Write((byte)(encoded >> 8));
                altitude.Write((byte)encoded);
            }
    }
}
