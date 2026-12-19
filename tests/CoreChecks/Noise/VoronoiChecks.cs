using MapGenerator.Core;
using static Assertions;

internal static class VoronoiChecks
{
    internal static void Run()
    {
        (int X, int Y)[] sites = [(-4, 0), (4, 0), (0, 6), (4, 0)];
        var noise = new VoronoiNoise(sites);
        for (int y = -7; y <= 9; y++)
            for (int x = -8; x <= 8; x++)
            {
                int expected = Enumerable.Range(0, sites.Length)
                    .OrderBy(i => Math.Sqrt(Math.Pow(x - sites[i].X, 2) + Math.Pow(y - sites[i].Y, 2))).First();
                Check(noise.Region(x, y) == expected, "MG-032 nearest");
            }
        sites[0] = (20, 20);
        Check(noise.Region(0, 0) == 0, "MG-032 tie and snapshot");
        var extremes = new VoronoiNoise([(int.MaxValue, int.MaxValue), (0, 0)]);
        Check(extremes.Region(int.MinValue, int.MinValue) == 1, "MG-032 overflow");
        Reject<ArgumentException>(() => _ = new VoronoiNoise([]), "MG-032 empty");
    }
}
