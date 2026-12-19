using System;

namespace MapGenerator.Core;

// Gradient noise in lattice coordinates. Period 256 on both axes.
public sealed class PerlinNoise
{
    private readonly int[] permutation = new int[256];

    public PerlinNoise(ulong seed)
    {
        var stream = new RandomStream(seed, "perlin.v1");
        for (int i = 0; i < permutation.Length; i++)
            permutation[i] = i;
        for (int i = 255; i > 0; i--)
        {
            int j = (int)(stream.Next() % (uint)(i + 1));
            (permutation[i], permutation[j]) = (permutation[j], permutation[i]);
        }
    }

    public double Sample(double x, double y)
    {
        if (!double.IsFinite(x) || !double.IsFinite(y))
            throw new ArgumentOutOfRangeException(nameof(x), "Perlin coordinates must be finite.");
        double left = Math.Floor(x), top = Math.Floor(y);
        int i = (int)(left % 256) & 255, j = (int)(top % 256);
        double u = x - left, v = y - top;
        double t = Fade(u);
        int a = permutation[i] + j, b = permutation[(i + 1) & 255] + j;
        double north = double.Lerp(Dot(a, u, v), Dot(b, u - 1, v), t);
        double south = double.Lerp(Dot(a + 1, u, v - 1), Dot(b + 1, u - 1, v - 1), t);
        return double.Lerp(north, south, Fade(v));
    }

    private static double Fade(double t) => t * t * t * (t * (6 * t - 15) + 10);

    private double Dot(int index, double x, double y) => (permutation[index & 255] & 7) switch
    {
        0 => x,
        1 => y,
        2 => -x,
        3 => -y,
        4 => x + y,
        5 => x - y,
        6 => y - x,
        _ => -x - y
    };
}
