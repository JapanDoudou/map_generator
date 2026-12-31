using MapGenerator.Core;
using static Assertions;

internal static class WetlandChecks
{
    internal static void Run()
    {
        var grid = new Grid(11, 8);
        var heights = new Layer<short>(grid);
        var bed = new Layer<byte>(grid);
        var humidity = new Layer<byte>(grid);
        for (int y = 0; y < 7; y++)
        {
            for (int x = 0; x < grid.Width; x++)
                heights[x, y] = 100;
            heights[4, y] = (short)(70 - 10 * y);
            bed[4, y] = 1;
        }
        heights[3, 2] = 60;
        heights[5, 2] = 60;
        heights[3, 3] = 51;
        heights[8, 2] = 90;
        heights[8, 5] = 0;
        heights[7, 5] = 5;
        humidity[3, 2] = 75;
        humidity[5, 2] = 74;
        humidity[3, 3] = 100;
        var water = PriorityFlood.Compute(heights, 0);
        var before = FlowDirections.Compute(water);
        heights[4, 2] = 30;
        var zones = WetlandMap.Compute(heights, water, bed, humidity);
        Check(zones[4, 2] == WetlandKind.River && zones[3, 2] == WetlandKind.Marsh, "MG-115 wet bank");
        Check(zones[5, 2] == WetlandKind.Floodplain && zones[3, 3] == WetlandKind.Dry, "MG-115 thresholds");
        Check(zones[8, 2] == WetlandKind.Floodplain, "MG-115 inland depression");
        Check(zones[8, 5] == WetlandKind.Lake && zones[7, 5] == WetlandKind.Floodplain, "MG-115 lake");
        Check(zones[4, 7] == WetlandKind.Ocean && zones[0, 6] == WetlandKind.Dry, "MG-115 ocean");
        Check(zones.CanFarm(new(0, 1, 3, 2)) && !zones.CanFarm(new(0, 1, 4, 2)), "MG-115 marsh corner");
        Check(!zones.CanFarm(new(6, 1, 3, 2)) && !zones.CanFarm(new(4, 0, 1, 1)), "MG-115 flood and river");
        Check(!zones.CanFarm(new(10, 0, int.MaxValue, 1)) && !zones.CanFarm(default), "MG-115 invalid area");
        var after = FlowDirections.Compute(water);
        for (int y = 0; y < 7; y++)
            Check(before[4, y] == after[4, y] && after[4, y] == (y + 1) * grid.Width + 4, "MG-115 downstream");
        Reject<ArgumentException>(() => WetlandMap.Compute(heights, water, bed, new(new Grid(1, 1))), "MG-115 grids");
        Reject<OperationCanceledException>(() => WetlandMap.Compute(heights, water, bed, humidity, new(true)), "MG-115 cancellation");
        var profile = new WorldProfile { Grid = new(97, 83), Seed = 77 };
        var first = NaturalTerrain.Generate(profile, 1, 17).Wetlands;
        foreach (int threads in new[] { 2, 4, 0 })
        {
            var next = NaturalTerrain.Generate(profile, threads, 13).Wetlands;
            for (int y = 0; y < profile.Grid.Height; y++)
                for (int x = 0; x < profile.Grid.Width; x++)
                    Check(first[x, y] == next[x, y], "MG-115 replay");
        }
    }
}
