using MapGenerator.Core;
using static Assertions;

internal static class CoastChecks
{
    internal static void Run()
    {
        var grid = new Grid(9, 7);
        var heights = new Layer<short>(grid);
        var bed = new Layer<byte>(grid);
        for (int y = 1; y <= 5; y++)
            for (int x = 1; x <= 7; x++)
                heights[x, y] = (short)(x == 7 ? 51 : 50);
        heights[2, 2] = 90;
        heights[2, 3] = 91;
        heights[4, 3] = 10;
        bed[2, 4] = 1;
        bed[4, 1] = 1;
        var water = PriorityFlood.Compute(heights, 10);
        var coast = CoastMap.Compute(heights, water, bed);
        Check(coast[1, 2] == CoastKind.Landing && coast.CanLand(1, 2), "MG-114 beach at both limits");
        Check(coast[7, 2] == CoastKind.Cliff && !coast.CanLand(7, 2), "MG-114 cliff");
        Check(coast[1, 3] == CoastKind.Beach && !coast.CanLand(1, 3), "MG-114 steep exit");
        Check(!coast.CanLand(1, 1) && !coast.CanLand(1, 4), "MG-114 no direct dry exit");
        Check(coast[4, 1] == CoastKind.None && coast[0, 3] == CoastKind.None, "MG-114 river and ocean");
        Check(water.IsLake(4, 3) && coast[4, 2] == CoastKind.None, "MG-114 lake shore");
        Reject<ArgumentException>(() => CoastMap.Compute(heights, water, new(new Grid(1, 1))), "MG-114 grids");
        Reject<OperationCanceledException>(() => CoastMap.Compute(heights, water, bed, new(true)), "MG-114 cancellation");
        var profile = new WorldProfile { Grid = new(97, 83), Seed = 77 };
        var first = NaturalTerrain.Generate(profile, 1, 17).Coast;
        foreach (int threads in new[] { 2, 4, 0 })
        {
            var next = NaturalTerrain.Generate(profile, threads, 13).Coast;
            for (int y = 0; y < profile.Grid.Height; y++)
                for (int x = 0; x < profile.Grid.Width; x++)
                    Check(first[x, y] == next[x, y], "MG-114 replay");
        }
    }
}
