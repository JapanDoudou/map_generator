using System;

namespace MapGenerator.Core;

public sealed class FractalNoise
{
    private readonly Func<double, double, double> sample;
    private readonly int octaves;

    public FractalNoise(Func<double, double, double> source, int octaves)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfLessThan(octaves, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(octaves, 32);
        sample = source;
        this.octaves = octaves;
    }

    public double Sample(double x, double y)
    {
        double sum = 0, total = 0, weight = 1;
        for (int i = 0; i < octaves; i++)
        {
            sum += weight * sample(x, y);
            total += weight;
            x *= 2;
            y *= 2;
            weight *= 0.5;
        }
        return sum / total;
    }
}
