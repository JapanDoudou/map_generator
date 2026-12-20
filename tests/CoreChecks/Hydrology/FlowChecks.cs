using MapGenerator.Core;
using static Assertions;

internal static class FlowChecks
{
    internal static void Run()
    {
        CheckGenerated();
        var terrain = new Layer<short>(new Grid(11, 7));
        for (int y = 0; y < 7; y++)
            for (int x = 0; x < 11; x++)
                terrain[x, y] = 10;
        terrain[0, 3] = 0;
        terrain[8, 3] = 0;
        terrain[5, 3] = 2;
        var water = PriorityFlood.Compute(terrain, 0);
        var flow = FlowDirections.Compute(water);
        Check(water.Surface[5, 3] == 10 && terrain[5, 3] == 2, "MG-037 filled pit");
        Check(flow[0, 3] == -1 && flow[8, 3] == -1, "MG-037 terminals");
        Check(flow[4, 3] == 2 * 11 + 3, "MG-037 stable plateau tie");
        CheckPaths(water, flow);
        Reject<OperationCanceledException>(() => FlowDirections.Compute(water, new(true)), "MG-037 cancellation");
        water.Surface[5, 3] = 1;
        Reject<ArgumentException>(() => FlowDirections.Compute(water), "MG-037 invalid sink");

        var slope = new Layer<short>(new Grid(3, 3));
        slope[1, 1] = 10;
        slope[1, 0] = slope[0, 1] = slope[1, 2] = slope[2, 1] = 2;
        var straight = FlowDirections.Compute(PriorityFlood.Compute(slope, 0));
        Check(straight[1, 1] == 1, "MG-037 eight straight beats ten diagonal");
        slope[1, 0] = slope[0, 1] = slope[1, 2] = slope[2, 1] = 3;
        var diagonal = FlowDirections.Compute(PriorityFlood.Compute(slope, 0));
        Check(diagonal[1, 1] == 0, "MG-037 ten diagonal beats seven straight");
        slope[1, 1] = short.MaxValue;
        slope[0, 0] = short.MinValue;
        var extreme = FlowDirections.Compute(PriorityFlood.Compute(slope, short.MinValue));
        Check(extreme[1, 1] == 0, "MG-037 full signed range");
    }

    private static void CheckGenerated()
    {
        var profile = new WorldProfile { Grid = new(97, 83), Seed = 77, Continents = new(3, 3) };
        var baseline = NaturalTerrain.Generate(profile, 1, 23);
        var classic = NaturalTerrain.Generate(profile with { Hydrology = new(MeanderPercent: 0) });
        var expected = FlowDirections.Compute(classic.Water);
        for (int y = 0; y < 83; y++)
            for (int x = 0; x < 97; x++)
                Check(classic.Downstream[x, y] == expected[x, y], "MG-090 classic");
        foreach (int value in new[] { -1, 101 })
            Reject<ArgumentException>(() => new WorldProfile { Hydrology = new(MeanderPercent: value) }.Validate(), "MG-090 range");
        CheckPaths(baseline.Water, baseline.Downstream);
        foreach (int threads in new[] { 2, 4, 0 })
        {
            var other = NaturalTerrain.Generate(profile, threads, 17);
            for (int y = 0; y < 83; y++)
                for (int x = 0; x < 97; x++)
                {
                    Check(baseline.Downstream[x, y] == other.Downstream[x, y], "MG-037 replay");
                    Check(baseline.Runoff.Discharge[x, y] == other.Runoff.Discharge[x, y], "MG-038 discharge replay");
                    Check(baseline.Runoff.Sources[x, y] == other.Runoff.Sources[x, y], "MG-038 sources replay");
                }
        }
    }

    private static void CheckPaths(DrainageMap water, Layer<int> flow)
    {
        var grid = flow.Grid;
        for (int start = 0; start < grid.Count; start++)
        {
            int x = start % grid.Width, y = start / grid.Width;
            var seen = new HashSet<int>();
            while (flow[x, y] != -1)
            {
                int next = flow[x, y];
                Check((uint)next < grid.Count && seen.Add(next), "MG-037 bounded acyclic path");
                int i = next % grid.Width, j = next / grid.Width;
                Check(Math.Max(Math.Abs(i - x), Math.Abs(j - y)) == 1, "MG-037 adjacent");
                Check(water.Surface[i, j] <= water.Surface[x, y], "MG-037 downstream");
                x = i;
                y = j;
            }
            Check(water.IsLake(x, y) || water.IsOcean(x, y), "MG-037 outlet");
        }
    }
}
