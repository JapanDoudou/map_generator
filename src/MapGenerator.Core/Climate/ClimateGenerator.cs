using System;
using System.Threading;

namespace MapGenerator.Core;

public sealed record ClimateMap(Layer<short> TemperatureC, Layer<byte> Humidity, Layer<byte> Forest);

public static class ClimateGenerator
{
    public static ClimateMap Compute(WorldProfile profile, Layer<short> bed, DrainageMap water,
        Layer<byte> channels, CancellationToken token = default)
    {
        profile.Validate();
        token.ThrowIfCancellationRequested();
        var grid = profile.Grid;
        if (grid != bed.Grid || grid != water.Surface.Grid || grid != channels.Grid)
            throw new ArgumentException("Climate layers must share the profile grid.");
        MemoryBudget.Check(20L * grid.Count + 16L * Math.Max(grid.Width, grid.Height), profile.MemoryBudgetBytes);
        var dry = new Layer<int>(grid);
        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
                if (!water.IsOcean(x, y) && !water.IsLake(x, y) && channels[x, y] == 0)
                    dry[x, y] = 1;
        }
        var distance = ShoreDistance.Compute(dry, token);
        var settings = profile.Climate;
        IClimateModel model = settings.Model switch
        {
            ClimateModel.Atmospheric => new AtmosphericClimate(profile, bed, water, token),
            ClimateModel.Voronoi => new VoronoiClimate(profile),
            _ => new LatitudinalClimate(profile)
        };
        var map = new ClimateMap(new(grid), new(grid), new(grid));
        double rainfall = 4 * Math.Log2(1 + profile.Hydrology.Rainfall) - 4;
        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
            {
                var (heat, moisture) = model.Sample(x, y);
                int altitude = Math.Max(0, bed[x, y] - profile.Terrain.SeaLevelMeters);
                double temperature = heat + settings.Heat - altitude * settings.LapseRate / 1000.0;
                map.TemperatureC[x, y] = (short)Math.Round(temperature);
                if (dry[x, y] == 0)
                {
                    map.Humidity[x, y] = 100;
                    continue;
                }
                double proximity = Math.Max(0, 1 - distance[x, y] / (settings.WaterReachTiles + 1));
                double humidity = Math.Clamp(moisture + settings.Moisture + rainfall + 22 * proximity, 0, 100);
                map.Humidity[x, y] = (byte)Math.Round(humidity);
                map.Forest[x, y] = ForestPotential.Estimate(temperature, humidity, settings.Forest);
            }
        }
        return map;
    }
}
