using MapGenerator.Core;
using static Assertions;

internal static class BiomeChecks
{
    private static void ChangeCount(ClimateModel model, int side)
    {
        var world = new WorldProfile
        {
            Grid = new(side, side),
            Seed = 77,
            Continents = new(3, 3),
            Terrain = new((int)(75000L * side * side / 1024 / 1024), 12),
            Climate = new(Model: model)
        };
        var terrain = NaturalTerrain.Generate(world);
        byte[] Generate(int count)
        {
            var profile = world with { Biomes = new(count, count) };
            var map = BiomeGenerator.Compute(profile, terrain.Climate, terrain.Water);
            var pixels = TerrainPalette.RenderBiomes(terrain with { Biomes = map });
            var colors = new HashSet<int>();
            for (int i = 0; i < pixels.Length; i += 3)
                colors.Add(pixels[i] << 16 | pixels[i + 1] << 8 | pixels[i + 2]);
            colors.Remove(0x122f43);
            colors.Remove(0x493c42);
            Check(colors.Count == count, $"MG-097 visible {colors.Count}/{count}");
            return pixels;
        }
        var seven = Generate(7);
        Check(!seven.SequenceEqual(Generate(4)), "MG-097 change");
        Check(seven.SequenceEqual(Generate(7)), "MG-097 replay");
    }

    private static void RegionalVote()
    {
        var grid = new Grid(25, 13);
        var bed = new Layer<short>(grid);
        var climate = new ClimateMap(new(grid), new(grid), new(grid));
        var profile = new WorldProfile { Grid = grid, BiomeSettings = new(Regions: 1, SmoothingPasses: 0) };
        foreach (int edge in new[] { 16, 8 })
        {
            for (int y = 1; y < 12; y++)
                for (int x = 1; x < 24; x++)
                {
                    bed[x, y] = 100;
                    climate.TemperatureC[x, y] = 15;
                    climate.Humidity[x, y] = (byte)(x < edge ? 38 : 75);
                    climate.Forest[x, y] = (byte)(x < edge ? 15 : 75);
                }
            climate.Humidity[12, 6] = 56;
            climate.Forest[12, 6] = 45;
            var map = BiomeGenerator.Compute(profile, climate, PriorityFlood.Compute(bed, 0));
            Check(map.Types[2, 6] == 3 && map.Types[22, 6] == 5, "MG-096 local extremes");
            Check(map.Types[12, 6] == (edge == 16 ? 3 : 5), "MG-096 regional vote on identical transition");
        }
    }

    internal static void Run()
    {
        ChangeCount(ClimateModel.Voronoi, 512);
        ChangeCount(ClimateModel.Latitudinal, 512);
        ChangeCount(ClimateModel.Atmospheric, 1024);
        RegionalVote();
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
        Check(baseline.Biomes.Regions[0, 0] == 0, "MG-096 ocean region");
        var fewer = NaturalTerrain.Generate(world with { BiomeSettings = new(Regions: 1) });
        int changed = 0, land = 0;
        var flat = TerrainPalette.RenderBiomes(baseline with
        {
            Biomes = baseline.Biomes with { Regions = fewer.Biomes.Regions }
        });
        Check(!pixels.SequenceEqual(flat), "MG-096 visible regional borders");
        for (int y = 0; y < world.Grid.Height; y++)
            for (int x = 0; x < world.Grid.Width; x++)
            {
                if (fewer.Biomes.Types[x, y] == 0)
                    continue;
                land++;
                Check(fewer.Biomes.Regions[x, y] == 1, "MG-096 single owner");
                if (baseline.Biomes.Types[x, y] != fewer.Biomes.Types[x, y])
                    changed++;
            }
        Check(changed > land / 10, $"MG-096 regional change {changed}/{land}");
        foreach (int threads in new[] { 2, 4, 0 })
            Check(pixels.SequenceEqual(TerrainPalette.RenderBiomes(NaturalTerrain.Generate(world, threads, 13))), "MG-042 replay");
    }
}
