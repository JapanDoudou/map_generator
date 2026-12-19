using System;

namespace MapGenerator.Core;

public sealed record TerrainSettings(int MinimumArea = 64, int SeaGap = 3, short SeaLevelMeters = 0,
    short MinimumMeters = -2400, short MaximumMeters = 4200, double CoastRoughness = 0.22, double MountainStrength = 1)
{
    internal void Validate()
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MinimumArea);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(SeaGap);
        if (!double.IsFinite(CoastRoughness) || CoastRoughness is < 0 or > 1)
            throw new ArgumentOutOfRangeException(nameof(CoastRoughness));
        if (!double.IsFinite(MountainStrength) || MountainStrength is < 0 or > 2)
            throw new ArgumentOutOfRangeException(nameof(MountainStrength));
        if (MinimumMeters >= SeaLevelMeters || SeaLevelMeters >= MaximumMeters)
            throw new ArgumentException("Terrain: require minimumMeters < seaLevelMeters < maximumMeters.");
    }
}
