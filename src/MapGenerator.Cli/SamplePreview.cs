using System;
using System.IO;
using System.Text;
using MapGenerator.Core;

internal static class SamplePreview
{
    internal static void Save(SampleMap map, string path)
    {
        var grid = map.Terrain.Grid;
        using var output = new BinaryWriter(File.Create(path));
        output.Write(Encoding.ASCII.GetBytes($"P6\n{grid.Width} {grid.Height}\n255\n"));
        for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
            {
                int color = SamplePalette.Color(map, x, y, PreviewLayer.Composite);
                output.Write((byte)(color >> 16));
                output.Write((byte)(color >> 8));
                output.Write((byte)color);
            }
    }
}
