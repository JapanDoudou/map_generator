using System;
using System.Threading;

namespace MapGenerator.Core;

internal static class GrassGenerator
{
    // Consume the exclusion mask in place. A histogram selects the top scores in O(tiles + 256).
    internal static Layer<byte>? Grow(WorldProfile profile, NaturalTerrain terrain, Layer<byte> mask, CancellationToken token)
    {
        if (profile.TallGrassPercent == 0)
            return null;
        var noise = new PerlinNoise(new RandomStream(profile.Seed, "grass.v1").Next());
        var counts = new int[256];
        int eligible = 0;
        var grid = mask.Grid;
        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
            {
                if (mask[x, y] != 0 || terrain.Biomes.Types[x, y] is 1 or 4)
                {
                    mask[x, y] = 0;
                    continue;
                }
                double patch = 100 * noise.Sample(x / 28d, y / 28d) + 35 * noise.Sample(x / 8d, y / 8d);
                byte score = (byte)Math.Clamp(95 + terrain.Climate.Humidity[x, y] * 0.6 + patch, 1, 255);
                mask[x, y] = score;
                counts[score]++;
                eligible++;
            }
        }
        int remaining = (int)((long)eligible * profile.TallGrassPercent / 100);
        if (remaining == 0)
            return null;
        int cutoff = 255;
        while (counts[cutoff] < remaining)
            remaining -= counts[cutoff--];
        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
            {
                int score = mask[x, y];
                bool selected = score > cutoff;
                if (score == cutoff && remaining > 0)
                {
                    selected = true;
                    remaining--;
                }
                mask[x, y] = selected ? (byte)1 : (byte)0;
            }
        }
        return mask;
    }
}
