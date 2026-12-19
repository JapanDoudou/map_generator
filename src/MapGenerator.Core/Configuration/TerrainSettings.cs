using System;

namespace MapGenerator.Core;

public sealed record TerrainSettings(int MinimumArea = 64, int SeaGap = 3)
{
    internal void Validate()
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MinimumArea);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(SeaGap);
    }
}
