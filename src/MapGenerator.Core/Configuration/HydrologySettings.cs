using System;

namespace MapGenerator.Core;

public sealed record HydrologySettings(int MinimumBasinTiles = HydrologySettings.DefaultBasin,
    int MinimumHeightMeters = HydrologySettings.DefaultHeight, int Rainfall = HydrologySettings.DefaultRain,
    int RiverDischarge = 512, int MaximumWidthTiles = 5, int BedDepthMeters = 2, int MeanderPercent = 70,
    int GradeDistanceTiles = 3, int RapidsPercent = 1200, int WaterfallPercent = 3500)
{
    internal const int DefaultBasin = 128;
    internal const int DefaultHeight = 800;
    internal const ushort DefaultRain = 1;

    internal void Validate()
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MinimumBasinTiles);
        ArgumentOutOfRangeException.ThrowIfNegative(MinimumHeightMeters);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(RiverDischarge);
        if (MaximumWidthTiles is < 3 or > 15 || MaximumWidthTiles % 2 == 0)
            throw new ArgumentOutOfRangeException(nameof(MaximumWidthTiles), "Expected an odd width from 3 to 15 tiles.");
        if (BedDepthMeters is < 1 or > 100)
            throw new ArgumentOutOfRangeException(nameof(BedDepthMeters));
        if (GradeDistanceTiles is < 1 or > 64)
            throw new ArgumentOutOfRangeException(nameof(GradeDistanceTiles));
        ArgumentOutOfRangeException.ThrowIfNegative(RapidsPercent);
        if (WaterfallPercent <= RapidsPercent)
            throw new ArgumentException("Le seuil des cascades doit dépasser celui des rapides.", nameof(WaterfallPercent));
        if (MeanderPercent is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(MeanderPercent));
        ArgumentOutOfRangeException.ThrowIfNegative(Rainfall);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(Rainfall, ushort.MaxValue);
    }
}
