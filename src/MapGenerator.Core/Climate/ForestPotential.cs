using System;

namespace MapGenerator.Core;

internal static class ForestPotential
{
    internal static byte Estimate(double celsius, double humidity, int density)
    {
        double warmth = Math.Clamp((celsius + 5) / 18, 0, 1);
        double heatStress = Math.Clamp((48 - celsius) / 18, 0, 1);
        double moisture = Math.Clamp((humidity - 20) / 65, 0, 1);
        return (byte)Math.Min(100, Math.Round(warmth * heatStress * moisture * density));
    }
}
