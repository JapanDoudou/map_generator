using System;

namespace MapGenerator.Core;

public sealed record HydrologySettings(int MinimumBasinTiles = HydrologySettings.DefaultBasin,
    int MinimumHeightMeters = HydrologySettings.DefaultHeight, int Rainfall = HydrologySettings.DefaultRain)
{
    internal const int DefaultBasin = 128;
    internal const int DefaultHeight = 800;
    internal const ushort DefaultRain = 1;

    internal void Validate()
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MinimumBasinTiles);
        ArgumentOutOfRangeException.ThrowIfNegative(MinimumHeightMeters);
        ArgumentOutOfRangeException.ThrowIfNegative(Rainfall);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(Rainfall, ushort.MaxValue);
    }
}
