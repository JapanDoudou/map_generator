using System;

namespace MapGenerator.Core;

public sealed record TerrainSettings(int MinimumArea = 64, int SeaGap = 3, short SeaLevelMeters = 0,
    short MinimumMeters = -2400, short MaximumMeters = 4200)
{
    internal void Validate()
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MinimumArea);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(SeaGap);
        if (MinimumMeters >= SeaLevelMeters || SeaLevelMeters >= MaximumMeters)
            throw new ArgumentException("Terrain: require minimumMeters < seaLevelMeters < maximumMeters.");
    }
}
