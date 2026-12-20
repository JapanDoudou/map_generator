using MapGenerator.Core;
using static Assertions;

internal static class RunoffChecks
{
    internal static void Run()
    {
        var fork = new Layer<int>(new Grid(2, 2));
        fork[0, 0] = fork[1, 0] = 2;
        fork[0, 1] = 3;
        fork[1, 1] = FlowDirections.Outlet;
        var storm = new Layer<ushort>(fork.Grid);
        storm[0, 0] = 40000;
        storm[1, 0] = 50000;
        storm[0, 1] = 7;
        var merged = Runoff.Compute(fork, new(fork.Grid), 0, rainfall: storm);
        Check(merged.Discharge[0, 1] == 90007 && merged.Discharge[1, 1] == 90007, "MG-038 two tributaries");

        var grid = new Grid(3, 3);
        var heights = new Layer<short>(grid);
        var rain = new Layer<ushort>(grid);
        var flow = new Layer<int>(grid);
        int[] next = [3, 4, 5, 4, 7, 4, 7, 8, -1];
        for (int i = 0; i < 9; i++)
        {
            flow[i % 3, i / 3] = next[i];
            rain[i % 3, i / 3] = (ushort)(i + 1);
            heights[i % 3, i / 3] = 900;
        }
        heights[2, 1] = 899;
        heights[2, 2] = 100;
        var water = Runoff.Compute(flow, heights, 100, minimumBasinTiles: 2, rainfall: rain);
        Check(water.Discharge[0, 1] == 5 && water.Discharge[2, 1] == 9, "MG-038 tributaries");
        Check(water.Discharge[1, 1] == 5 + 9 + 2 + 5, "MG-038 confluence and local rain");
        Check(water.Discharge[2, 2] == 36, "MG-038 outlet conservation");
        Check(water.Sources[0, 1] == 1 && water.Sources[2, 1] == 0, "MG-038 altitude above sea");
        Check(water.Sources[1, 1] == 0 && water.Sources[1, 2] == 0, "MG-038 no downstream duplicate");
        var uniform = Runoff.Compute(flow, heights, 100, minimumBasinTiles: 6);
        Check(uniform.Sources[1, 1] == 1 && uniform.Discharge[2, 2] == 8, "MG-038 inclusive basin");
        var dry = Runoff.Compute(flow, heights, 100, minimumBasinTiles: 1, rainfall: new(grid));
        Check(dry.Sources[0, 0] == 0 && dry.Discharge[2, 2] == 0, "MG-038 dry basin");
        Reject<OperationCanceledException>(() => Runoff.Compute(flow, heights, 100, token: new(true)), "MG-038 cancelled");
        Reject<ArgumentException>(() => Runoff.Compute(flow, new(new Grid(1, 1)), 100), "MG-038 dimensions");
        Reject<ArgumentOutOfRangeException>(() => Runoff.Compute(flow, heights, 100, minimumBasinTiles: 0), "MG-038 basin");
        flow[2, 2] = 0;
        Reject<ArgumentException>(() => Runoff.Compute(flow, heights, 100), "MG-038 non-neighbor");
        flow[2, 2] = 9;
        Reject<ArgumentException>(() => Runoff.Compute(flow, heights, 100), "MG-038 outside");
        flow[2, 2] = 7;
        Reject<ArgumentException>(() => Runoff.Compute(flow, heights, 100), "MG-038 cycle");
    }
}
