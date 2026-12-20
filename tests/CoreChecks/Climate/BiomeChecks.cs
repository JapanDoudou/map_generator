using MapGenerator.Core;
using static Assertions;

internal static class BiomeChecks
{
    internal static void Run()
    {
        var grid = new Grid(31, 17);
        var bed = new Layer<short>(grid);
        var climate = new ClimateMap(new(grid), new(grid), new(grid));
        for (int y = 1; y < 16; y++)
            for (int x = 1; x < 30; x++)
            {
                bed[x, y] = 100;
                climate.TemperatureC[x, y] = (short)(x < 15 ? -20 : 32);
                climate.Humidity[x, y] = 10;
            }
        bed[18, 8] = 0;
        climate.TemperatureC[6, 8] = 32;
        var water = PriorityFlood.Compute(bed, 0);
        var profile = new WorldProfile { Grid = grid, BiomeSettings = new(210, 1, 1) };
        BiomeMap Compute(WorldProfile p) => BiomeGenerator.Compute(p, climate, water);
        // The only nucleus of seed 7 lies at (0, 4), offshore.
        var offshore = Compute(profile with { Seed = 7 });
        Check(water.IsOcean(0, 4) && offshore.Types[0, 4] == 0 && offshore.Types[20, 8] == 4, "MG-042 offshore nucleus");
        var map = Compute(profile);
        Check(map.Types[6, 8] == 1 && map.Types[20, 8] == 4, "MG-042 cold and desert");
        Check(map.Types[0, 0] == 0 && map.Types[18, 8] == 0, "MG-042 ocean and lake");
        Check(Enumerable.Range(0, grid.Count).Count(i => map.Types[i % 31, i / 31] == 1) == 210, "MG-042 area");
        Reject<ArgumentException>(() => Compute(profile with { BiomeSettings = new(211, 1, 1) }), "MG-042 area limit");
        Reject<ArgumentException>(() => Compute(profile with { BiomeSettings = new(210, 1, 0) }), "MG-042 unsmoothed speck");
        Reject<ArgumentException>(() => Compute(profile with { Biomes = new(3, 3) }), "MG-042 incompatible");
        Reject<ArgumentException>(() => Compute(profile with { BiomeSettings = new(0) }), "MG-042 invalid");
        Reject<ArgumentException>(() => Compute(profile with { Biomes = new(2, 8) }), "MG-042 maximum");
        Reject<OperationCanceledException>(() => BiomeGenerator.Compute(profile, climate, water, new(true)), "MG-042 cancel");
        foreach (var invalid in new BiomeSettings[] { new(Regions: 0), new(Regions: 65), new(SmoothingPasses: -1), new(SmoothingPasses: 6) })
            Reject<ArgumentException>(() => Compute(profile with { BiomeSettings = invalid }), "MG-042 bounds");
        Check(ProfileJson.Read(ProfileJson.Write(profile)).BiomeSettings == profile.BiomeSettings, "MG-042 JSON");
        Reject<ArgumentException>(() => Compute(profile with { Grid = new(8, 8) }), "MG-042 dimensions");
        var world = new WorldProfile { Grid = new(97, 83), Seed = 77, Biomes = new(3, 5) };
        var baseline = NaturalTerrain.Generate(world, 1, 17);
        Check(baseline.Biomes.Count is >= 3 and <= 5, "MG-042 range");
        var pixels = TerrainPalette.RenderBiomes(baseline);
        Reject<OperationCanceledException>(() => TerrainPalette.RenderBiomes(baseline, new(true)), "MG-042 palette cancel");
        var fewer = NaturalTerrain.Generate(world with { BiomeSettings = new(Regions: 1) });
        Check(!pixels.SequenceEqual(TerrainPalette.RenderBiomes(fewer)), "MG-042 regional bias");
        foreach (int threads in new[] { 2, 4, 0 })
            Check(pixels.SequenceEqual(TerrainPalette.RenderBiomes(NaturalTerrain.Generate(world, threads, 13))), "MG-042 replay");
    }
}
