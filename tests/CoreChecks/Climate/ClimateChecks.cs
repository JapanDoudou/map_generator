using System;
using MapGenerator.Core;
using static Assertions;

internal static class ClimateChecks
{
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
