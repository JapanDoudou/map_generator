using MapGenerator.Core;
using static Assertions;

internal static class NoiseChecks
{
    internal static void Run()
    {
        var perlin = new PerlinNoise(42);
        Check(perlin.Sample(0.5, 0.5) == 0.25, "MG-031 midpoint");
        Check(perlin.Sample(-1.5, -2.5) == -0.5, "MG-031 negative");
        Check(perlin.Sample(-3, 5) == 0, "MG-031 lattice");
        var single = new FractalNoise(perlin.Sample, 1);
        Check(single.Sample(-0.2, 1.7) == perlin.Sample(-0.2, 1.7), "MG-031 identity");
        var linear = new FractalNoise((x, y) => x + y, 2);
        Check(linear.Sample(1, 2) == 4, "MG-031 normalized");
        Reject<ArgumentOutOfRangeException>(() => _ = new FractalNoise(perlin.Sample, 0), "MG-031 empty");
        Reject<ArgumentOutOfRangeException>(() => perlin.Sample(double.NaN, 0), "MG-031 invalid");
    }
}
