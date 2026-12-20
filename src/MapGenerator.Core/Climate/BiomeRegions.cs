using System;

namespace MapGenerator.Core;

internal sealed class BiomeRegions
{
    private readonly VoronoiNoise noise;
    private readonly (int Heat, int Moisture)[] biases;
    private readonly FractalNoise warp;
    private readonly double scale;

    internal BiomeRegions(WorldProfile profile)
    {
        var grid = profile.Grid;
        var random = new RandomStream(profile.Seed, "biomes.regions.v1");
        int count = profile.BiomeSettings.Regions;
        var nuclei = new (int, int)[count];
        biases = new (int, int)[count];
        warp = new(new PerlinNoise(random.Next()).Sample, 4);
        scale = Math.Sqrt((double)grid.Count / count);
        for (int i = 0; i < count; i++)
        {
            nuclei[i] = ((int)(random.Next() % (uint)grid.Width), (int)(random.Next() % (uint)grid.Height));
            biases[i] = ((int)(random.Next() % 7) - 3, (int)(random.Next() % 25) - 12);
        }
        noise = new(nuclei);
    }

    internal byte Owner(int x, int y)
    {
        double u = x / scale * 2, v = y / scale * 2;
        int dx = (int)Math.Round(warp.Sample(u, v) * scale * 0.6);
        int dy = (int)Math.Round(warp.Sample(u + 17, v + 31) * scale * 0.6);
        return (byte)noise.Region(x + dx, y + dy);
    }

    internal (int Heat, int Moisture) Bias(byte owner) => biases[owner];
}
