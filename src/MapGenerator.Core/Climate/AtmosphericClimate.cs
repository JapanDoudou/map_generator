using System.Threading;

namespace MapGenerator.Core;

internal sealed class AtmosphericClimate : IClimateModel
{
    private readonly LatitudinalClimate latitude;
    private readonly Layer<float> transport;
    private readonly ClimateSettings settings;

    internal AtmosphericClimate(WorldProfile profile, Layer<short> bed, DrainageMap water, CancellationToken token)
    {
        latitude = new(profile);
        settings = profile.Climate;
        transport = MoistureTransport.Compute(settings, bed, water, token);
    }

    public (double Celsius, double Humidity) Sample(int x, int y)
    {
        var (heat, humidity) = latitude.Sample(x, y);
        double influence = settings.LatitudeInfluence / 100.0;
        double thermal = double.Lerp(18, heat, influence);
        double baseline = double.Lerp(50, humidity, influence);
        double moisture = double.Lerp(baseline, transport[x, y], settings.WindStrength / 150.0);
        return (thermal, moisture);
    }
}
