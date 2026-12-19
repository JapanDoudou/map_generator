using MapGenerator.Core;
using static Assertions;

internal static class DrainageChecks
{
    internal static void Run()
    {
        var grid = new Grid(9, 5);
        var terrain = new Layer<short>(grid);
        for (int y = 1; y <= 3; y++)
            for (int x = 1; x <= 7; x++)
                terrain[x, y] = 20;
        terrain[2, 1] = 8;
        terrain[2, 2] = 1;
        terrain[3, 2] = 5;
        terrain[6, 2] = 2;
        terrain[6, 1] = 11;
        terrain[7, 3] = 7;
        var water = PriorityFlood.Compute(terrain, 0, [(2, 2)]);
        Check(water.IsLake(2, 2) && water.IsLake(3, 2) && !water.IsLake(2, 1), "MG-036 lake extent");
        Check(water.Surface[2, 2] == 8 && water.Surface[3, 2] == 8, "MG-036 lake level");
        Check(!water.IsLake(6, 2) && water.Surface[6, 2] == 7, "MG-036 lower diagonal saddle");
        Check(terrain[6, 2] == 2 && terrain[2, 2] == 1, "MG-036 preserve relief");
        Reject<ArgumentException>(() => PriorityFlood.Compute(terrain, 0, [(2, 1)]), "MG-036 dry saddle");
        Reject<ArgumentOutOfRangeException>(() => PriorityFlood.Compute(terrain, 0, [(9, 0)]), "MG-036 outside");
        Reject<OperationCanceledException>(() => PriorityFlood.Compute(terrain, 0, token: new(true)), "MG-036 cancellation");

        var island = new Layer<short>(new Grid(3, 3));
        island[1, 0] = island[0, 1] = island[2, 1] = island[1, 2] = 10;
        island[1, 1] = -4;
        var sea = PriorityFlood.Compute(island, 1);
        Check(sea.IsOcean(0, 0) && !sea.IsOcean(1, 1) && sea.IsLake(1, 1), "MG-036 diagonal water");
        Check(sea.Surface[1, 1] == 1 && sea.Surface[0, 0] == 1, "MG-036 sea level");
        var relief = new Heightmap(new(1, new(island.Grid)), island);
        Reject<ArgumentException>(() => TerrainPalette.RenderDrained(relief, new(), water), "MG-036 mismatched grids");
        var deep = TerrainPalette.RenderDrained(relief, new(SeaLevelMeters: 1), sea);
        island[1, 1] = 0;
        var pixels = TerrainPalette.Render(relief, new(SeaLevelMeters: 1));
        Check(deep[13] < pixels[13], "MG-036 lake depth");
        Check(!pixels.AsSpan(0, 3).SequenceEqual(pixels.AsSpan(12, 3)), "MG-036 lake distinct from ocean");
        Reject<ArgumentException>(() => PriorityFlood.Compute(island, -5), "MG-036 no outlet");
    }
}
