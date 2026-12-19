using MapGenerator.Core;
using static Assertions;

internal static class ContinentChecks
{
    internal static void Run()
    {
        CheckDistribution();
        var grid = new Grid(87, 65);
        var profile = new WorldProfile { Grid = grid, Seed = 42, Terrain = new(MinimumArea: 450, SeaGap: 3) };
        foreach (int count in new[] { 1, 3 })
        {
            var parameters = profile with { Continents = new(count, count) };
            var map = ContinentGenerator.Generate(parameters);
            var replay = ContinentGenerator.Generate(parameters);
            Check(map.Count == count, "MG-033 target");
            int[] areas = new int[count + 1];
            for (int y = 0; y < grid.Height; y++)
                for (int x = 0; x < grid.Width; x++)
                {
                    int id = map.Regions[x, y];
                    Check(id == replay.Regions[x, y], "MG-033 replay");
                    areas[id]++;
                    if (id == 0)
                        continue;
                    Check(x > 0 && y > 0 && x < 86 && y < 64, "MG-033 coast");
                    for (int j = Math.Max(0, y - 3); j <= Math.Min(y + 3, 64); j++)
                        for (int i = Math.Max(0, x - 3); i <= Math.Min(x + 3, 86); i++)
                            Check(map.Regions[i, j] == 0 || map.Regions[i, j] == id, "MG-033 strait");
                }
            Check(areas.Skip(1).All(area => area >= 450), "MG-033 area");
        }
        Reject<ArgumentException>(() => ContinentGenerator.Generate(profile with { Grid = new(8, 8) }), "MG-033 impossible");
        Reject<ArgumentException>(() => ContinentGenerator.Generate(profile with
        {
            Continents = new(2, 2),
            Terrain = new(SeaGap: int.MaxValue)
        }), "MG-088 no room for a second nucleus");
        Reject<ArgumentException>(() => ContinentGenerator.Generate(profile with { MemoryBudgetBytes = 12 }), "MG-033 budget");
        Reject<ArgumentException>(() => ContinentGenerator.Generate(profile with { Terrain = new(SeaGap: 0) }), "MG-033 gap");
        Reject<OperationCanceledException>(() => ContinentGenerator.Generate(profile, new(true)), "MG-033 cancellation");
    }

    private static void CheckDistribution()
    {
        const int side = 256;
        foreach (ulong seed in new ulong[] { 42, 77, 1234 })
        {
            var profile = new WorldProfile { Grid = new(side, side), Seed = seed, Continents = new(4, 4), Terrain = new(MinimumArea: 4600) };
            var land = ContinentGenerator.Generate(profile).Regions;
            int[] areas = new int[5];
            int horizontal = 0, vertical = 0;
            for (int i = 1; i < side - 1; i++)
            {
                if (land[i, side / 2] != 0)
                    horizontal++;
                if (land[side / 2, i] != 0)
                    vertical++;
                int row = 0, column = 0;
                for (int j = 1; j < side - 1; j++)
                {
                    areas[land[i, j]]++;
                    row = land[j, i] != 0 && (land[j, i - 1] == 0 || land[j, i + 1] == 0) ? row + 1 : 0;
                    column = land[i, j] != 0 && (land[i - 1, j] == 0 || land[i + 1, j] == 0) ? column + 1 : 0;
                    Check(Math.Max(row, column) < side / 12, $"MG-088 straight coast {seed} {i} {j} {row} {column}");
                }
            }
            Check(horizontal > side / 10 && vertical > side / 10, "MG-088 ocean cross");
            int smallest = areas.Skip(1).Min();
            Check(smallest >= 4600 && areas.Skip(1).Max() > smallest * 1.25, "MG-088 varied areas");
        }
    }
}
