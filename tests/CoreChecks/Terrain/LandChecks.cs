using MapGenerator.Core;
using static Assertions;

internal static class LandChecks
{
    internal static void Run()
    {
        var grid = new Grid(9, 5);
        var heights = new Layer<short>(grid);
        var regions = new Layer<int>(grid);
        var settings = new TerrainSettings(MinimumArea: 3);
        foreach (int x in new[] { 1, 2, 6, 7 })
            foreach (int y in new[] { 1, 2 })
            {
                regions[x, y] = x < 4 ? 1 : 2;
                heights[x, y] = 50;
            }
        heights[3, 3] = 2;
        Check(LandComponents.Count(heights, settings) == new LandCount(2, 1), "MG-035 diagonal island");
        for (int x = 3; x <= 5; x++)
            heights[x, 1] = 12;
        Check(LandComponents.Count(heights, settings) == new LandCount(1, 1), "MG-035 merged");
        heights[1, 2] = -4;
        var source = new Heightmap(new(2, regions), heights);
        var fixedMap = LandComponents.Repair(source, settings);
        Check(LandComponents.Count(fixedMap.Elevation, settings) == new LandCount(2, 0), "MG-035 recount");
        Check(fixedMap.Elevation[1, 2] > 0 && fixedMap.Elevation[1, 1] == 50 && heights[4, 1] == 12, "MG-035 preserve");
        Reject<ArgumentException>(() => LandComponents.Repair(source with { Land = new(3, regions) }, settings), "MG-035 inconsistent");
        Reject<OperationCanceledException>(() => LandComponents.Count(heights, settings, new(true)), "MG-035 cancellation");
        foreach (ulong seed in new ulong[] { 0, 1, 77, 1234 })
        {
            var profile = new WorldProfile { Grid = new(101, 83), Seed = seed, Continents = new(1, 4) };
            var map = HeightmapGenerator.Generate(profile);
            Check(map.Land.Count is >= 1 and <= 4, "MG-035 inclusive range");
            Check(LandComponents.Count(map.Elevation, profile.Terrain) == new LandCount(map.Land.Count, 0), "MG-035 seeds");
        }
    }
}
