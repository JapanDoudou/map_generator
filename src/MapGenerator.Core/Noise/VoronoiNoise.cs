using System;

namespace MapGenerator.Core;

public sealed class VoronoiNoise
{
    private readonly (int X, int Y)[] sites;

    public VoronoiNoise(ReadOnlySpan<(int X, int Y)> nuclei)
    {
        if (nuclei.IsEmpty)
            throw new ArgumentException("Voronoi requires at least one nucleus.", nameof(nuclei));
        sites = nuclei.ToArray();
    }

    // O(n) per query. Exact squared distance, including opposite Int32 extremes.
    public int Region(int x, int y)
    {
        int winner = 0;
        Int128 best = Int128.MaxValue;
        for (int i = 0; i < sites.Length; i++)
        {
            Int128 dx = (long)x - sites[i].X, dy = (long)y - sites[i].Y;
            Int128 distance = dx * dx + dy * dy;
            if (distance >= best)
                continue;
            best = distance;
            winner = i;
        }
        return winner;
    }
}
