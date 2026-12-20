using System;
using MapGenerator.Core;
using static Assertions;

internal static class ClimateChecks
{
    private static void WindChecks()
    {
        var grid = new Grid(23, 23);
        var bed = new Layer<short>(grid);
        var rivers = new Layer<byte>(grid);
        for (int y = 1; y < 22; y++)
            for (int x = 1; x < 22; x++)
                bed[x, y] = (short)(x == 11 || y == 11 ? 2300 : 10);
        var water = PriorityFlood.Compute(bed, 0);
        Check(new ClimateSettings().Model == ClimateModel.Atmospheric, "MG-094 default");
        Reject<ArgumentException>(() => new WorldProfile { Climate = new(Wind: (WindDirection)4) }.Validate(), "MG-094 invalid wind");
        foreach (var wind in Enum.GetValues<WindDirection>())
        {
            var profile = new WorldProfile
            {
                Grid = grid,
                Climate = new ClimateSettings(Model: ClimateModel.Atmospheric, Wind: wind, LatitudeInfluence: 0, WaterReachTiles: 1)
            };
            var map = ClimateGenerator.Compute(profile, bed, water, rivers);
            int dx = wind switch { WindDirection.West => 1, WindDirection.East => -1, _ => 0 };
            int dy = wind switch { WindDirection.North => 1, WindDirection.South => -1, _ => 0 };
            int x = dx == 0 ? 6 : 11;
            int y = dy == 0 ? 6 : 11;
            Check(map.Humidity[x - dx, y - dy] > map.Humidity[x + dx, y + dy] + 20, $"MG-094 shadow {wind}");
            var still = profile with { Climate = profile.Climate with { WindStrength = 0 } };
            var calm = ClimateGenerator.Compute(still, bed, water, rivers);
            Check(calm.Humidity[x - dx, y - dy] == calm.Humidity[x + dx, y + dy], "MG-094 calm");
        }
    }

    private static void CompareModels()
    {
        var world = new WorldProfile { Grid = new(97, 83), Seed = 77 };
        var baseline = NaturalTerrain.Generate(world, 1, 17);
        var original = TerrainPalette.RenderNatural(baseline, world.Terrain);
        var temperatures = new List<byte[]>();
        foreach (var model in Enum.GetValues<ClimateModel>())
        {
            var profile = world with { Climate = new(Model: model) };
            var reference = TerrainPalette.RenderClimate(NaturalTerrain.Generate(profile, 1, 17));
            Check(temperatures.All(previous => !previous.SequenceEqual(reference.Temperature)), "MG-095 distinct models");
            temperatures.Add(reference.Temperature);
            foreach (int threads in new[] { 2, 4, 0 })
            {
                var terrain = NaturalTerrain.Generate(profile, threads, 13);
                Check(original.SequenceEqual(TerrainPalette.RenderNatural(terrain, profile.Terrain)), "MG-095 fixed terrain");
                var replay = TerrainPalette.RenderClimate(terrain);
                Check(reference.Temperature.SequenceEqual(replay.Temperature), "MG-095 temperature");
                Check(reference.Humidity.SequenceEqual(replay.Humidity), "MG-095 moisture");
                Check(reference.Forest.SequenceEqual(replay.Forest), "MG-095 forest");
            }
        }
        Reject<OperationCanceledException>(() => TerrainPalette.RenderClimate(baseline, new(true)), "MG-095 cancel");
    }

    internal static void Run()
    {
        var profile = ProfileJson.Read("""{"version":1,"climate":{"model":"Latitudinal"}}""");
        Check(ProfileJson.Write(profile).Contains("Latitudinal", StringComparison.Ordinal), "MG-041 model");
        Check(ProfileJson.Read(ProfileJson.Write(profile)).Climate == profile.Climate, "MG-041 JSON");
        var grid = new Grid(31, 31);
        var bed = new Layer<short>(grid);
        for (int y = 0; y < grid.Height; y++)
            for (int x = 1; x < grid.Width; x++)
                bed[x, y] = 100;
        bed[19, 15] = 2100;
        var rivers = new Layer<byte>(grid);
        rivers[28, 15] = 1;
        var water = PriorityFlood.Compute(bed, 0);
        var settings = profile.Climate with { WarpPercent = 0, WaterReachTiles = 5 };
        ClimateMap Compute(ClimateSettings climate) =>
            ClimateGenerator.Compute(profile with { Grid = grid, Climate = climate }, bed, water, rivers);
        var regional = profile.Climate with { Model = ClimateModel.Voronoi, Regions = 12, Transition = 0, LapseRate = 0 };
        var sharp = Compute(regional);
        var smooth = Compute(regional with { Transition = 80 });
        var replay = Compute(regional);
        var warped = Compute(regional with { WarpPercent = 0 });
        int changed = 0, displaced = 0;
        var values = new HashSet<short>();
        for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
            {
                short value = sharp.TemperatureC[x, y];
                values.Add(value);
                Check(value == replay.TemperatureC[x, y], "MG-093 repeat");
                if (value != smooth.TemperatureC[x, y])
                    changed++;
                if (value != warped.TemperatureC[x, y])
                    displaced++;
            }
        Check(values.Count is > 2 and <= 12 && changed > 100 && displaced > 10, "MG-093 regions and transitions");
        Reject<ArgumentException>(() => Compute(regional with { Regions = 0 }), "MG-093 region limit");
        CompareModels();
        WindChecks();
        var map = Compute(settings);
        Check(map.TemperatureC[18, 15] - map.TemperatureC[19, 15] == 12, "MG-041 summit");
        Check(map.TemperatureC[18, 0] < 0 && map.TemperatureC[18, 30] < 0, "MG-041 poles");
        Check(map.Humidity[18, 15] > map.Humidity[18, 10], "MG-041 tropics");
        Check(map.Humidity[1, 10] > map.Humidity[18, 10], "MG-041 coast");
        Check(map.Humidity[27, 15] > map.Humidity[18, 15], "MG-041 river");
        Check(map.Forest[28, 15] == 0 && map.Forest[18, 15] > 0, "MG-041 forest");
        var warmer = Compute(settings with { Heat = 8, Moisture = -25, Forest = 50 });
        Check(warmer.TemperatureC[18, 15] == map.TemperatureC[18, 15] + 8, "MG-041 heat");
        Check(warmer.Humidity[18, 15] == map.Humidity[18, 15] - 25, "MG-041 moisture");
        Check(warmer.Forest[18, 15] < map.Forest[18, 15], "MG-041 density");
        Reject<ArgumentException>(() => ClimateGenerator.Compute(profile, bed, water, rivers), "MG-041 grid");
        var dry = Compute(settings with { EquatorAridity = 100 });
        Check(dry.Humidity[18, 15] < 20 && dry.Forest[18, 15] == 0, "MG-041 desert");
        Reject<ArgumentException>(() => Compute(settings with { EquatorPercent = 0 }), "MG-041 bounds");
        Reject<ArgumentException>(() => Compute(settings with { Model = (ClimateModel)99 }), "MG-041 model");
        Reject<OperationCanceledException>(() => ClimateGenerator.Compute(profile with { Grid = grid }, bed, water, rivers, new(true)), "MG-041 cancel");
    }
}
