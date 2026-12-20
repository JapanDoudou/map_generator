using System;

namespace MapGenerator.Core;

internal interface IClimateModel
{
    (double Celsius, double Humidity) Sample(int x, int y);
}

internal sealed class LatitudinalClimate(WorldProfile profile) : IClimateModel
{
    private readonly FractalNoise warp = new(new PerlinNoise(new RandomStream(profile.Seed, "latitude.v1").Next()).Sample, 4);

    public (double Celsius, double Humidity) Sample(int x, int y)
    {
        var settings = profile.Climate;
        double scale = Math.Max(1, profile.Grid.Height - 1);
        double equator = settings.EquatorPercent / 100.0;
        double offset = y / scale - equator;
        double latitude = Math.Abs(offset) / (offset < 0 ? equator : 1 - equator);
        double noise = warp.Sample(5.0 * x / scale, 5.0 * y / scale);
        latitude = Math.Clamp(latitude + noise * settings.WarpPercent * 0.004 * (1 - latitude), 0, 1);
        double degrees = latitude * 90;
        double belt = degrees * 100 / settings.BeltPercent;
        double heat = double.Lerp(29, settings.PolarC, Math.Pow(latitude, 1.45));
        double humidity = 50 + (31 - 0.76 * settings.EquatorAridity) * Peak(belt, 13)
            - 38 * Peak(belt - 30, 11) + 17 * Peak(degrees - 56, 14) - 25 * latitude * latitude;
        return (heat, humidity);
    }

    private static double Peak(double offset, double width) => Math.Exp(-offset * offset / (width * width));
}
