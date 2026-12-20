using System;

namespace MapGenerator.Core;

public sealed record BiomeSettings(int MinimumAreaTiles = 1, int Regions = 24, int SmoothingPasses = 2)
{
    internal void Validate(int maximum)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maximum, BiomeGenerator.TypeCount, nameof(WorldProfile.Biomes));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MinimumAreaTiles);
        ArgumentOutOfRangeException.ThrowIfLessThan(Regions, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(Regions, 64);
        ArgumentOutOfRangeException.ThrowIfNegative(SmoothingPasses);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(SmoothingPasses, 5);
    }
}
