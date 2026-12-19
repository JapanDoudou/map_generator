using MapGenerator.Core;
using static Assertions;

internal static class ReliefChecks
{
    internal static void Run()
    {
        var grid = new Grid(137, 103);
        var profile = new WorldProfile
        {
            Grid = grid,
            Seed = 73,
            Continents = new(3, 3),
            Terrain = new(SeaLevelMeters: 100, MinimumMeters: -600, MaximumMeters: 2500)
        };
        var first = HeightmapGenerator.Generate(profile, 1, 29);
        int peak = 0, depth = 0;
        var coast = new HashSet<int>();
        for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
            {
                int z = first.Elevation[x, y];
                Check(z >= -600 && z <= 2500, "MG-034 limits");
                Check((z > 100) == (first.Land.Regions[x, y] != 0), "MG-034 sea");
                peak = Math.Max(peak, z);
                depth = Math.Min(depth, z);
                if (x > 0 && z > 100 && first.Elevation[x - 1, y] <= 100)
                    coast.Add(x);
            }
        Check(peak > 1600 && depth < 0 && coast.Count > 15, "MG-034 peaks and warped shore");
        foreach (int threads in new[] { 2, 4, 0 })
        {
            var next = HeightmapGenerator.Generate(profile, threads, 17);
            for (int y = 0; y < grid.Height; y++)
                for (int x = 0; x < grid.Width; x++)
                    Check(first.Elevation[x, y] == next.Elevation[x, y], "MG-034 deterministic");
        }
        Reject<ArgumentException>(() => HeightmapGenerator.Generate(profile with { Terrain = new(MaximumMeters: 0) }), "MG-034 range");
        Reject<OperationCanceledException>(() => HeightmapGenerator.Generate(profile, token: new(true)), "MG-034 cancelled");
    }
}
