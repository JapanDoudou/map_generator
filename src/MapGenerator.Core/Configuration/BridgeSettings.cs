using System;

namespace MapGenerator.Core;

public sealed record BridgeSettings(int MaximumSpanTiles = 4096, int MaximumRiseMeters = 250)
{
    internal void Validate()
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaximumSpanTiles);
        if (MaximumRiseMeters is < 0 or > ushort.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(MaximumRiseMeters));
    }
}
