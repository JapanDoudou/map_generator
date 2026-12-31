using System;
using System.Threading;

namespace MapGenerator.Core;

public enum WetlandKind
{
    Dry,
    Ocean,
    Lake,
    River,
    Floodplain,
    Marsh
}

public sealed class WetlandMap
{
    private const int BankRiseMeters = 10;
    private const int MarshHumidityPercent = 75;
    private readonly Layer<byte> kinds;

    private WetlandMap(Grid grid) => kinds = new(grid);

    public WetlandKind this[int x, int y] => (WetlandKind)kinds[x, y];

    // Hydrological eligibility only. Occupation, slope and access are independent constraints.
    public bool CanFarm(TileArea area, CancellationToken token = default)
    {
        if (!area.Fits(kinds.Grid))
            return false;
        for (int y = area.Y; y < area.Bottom; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = area.X; x < area.Right; x++)
                if (this[x, y] != WetlandKind.Dry)
                    return false;
        }
        return true;
    }

    // O(width * height), one byte per tile. Banks follow the water surface above the incised bed.
    public static WetlandMap Compute(Layer<short> heights, DrainageMap water, Layer<byte> riverFootprint,
        Layer<byte> humidity, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        var grid = heights.Grid;
        if (grid != water.Surface.Grid || grid != riverFootprint.Grid || grid != humidity.Grid)
            throw new ArgumentException("Wetlands: incompatible layer dimensions.");
        var result = new WetlandMap(grid);
        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
                result.kinds[x, y] = (byte)Classify(x, y);
        }
        return result;

        WetlandKind Classify(int x, int y)
        {
            if (water.IsOcean(x, y))
                return WetlandKind.Ocean;
            if (water.IsLake(x, y))
                return WetlandKind.Lake;
            if (riverFootprint[x, y] != 0)
                return WetlandKind.River;
            int height = heights[x, y];
            if (height >= water.Surface[x, y] && !LowBank(x, y, height))
                return WetlandKind.Dry;
            return humidity[x, y] >= MarshHumidityPercent ? WetlandKind.Marsh : WetlandKind.Floodplain;
        }

        bool LowBank(int x, int y, int height) => NearWater(x - 1, y, height) || NearWater(x + 1, y, height)
            || NearWater(x, y - 1, height) || NearWater(x, y + 1, height);

        bool NearWater(int x, int y, int height)
        {
            if ((uint)x >= grid.Width || (uint)y >= grid.Height)
                return false;
            if (riverFootprint[x, y] == 0 && !water.IsLake(x, y))
                return false;
            return Math.Abs(height - water.Surface[x, y]) <= BankRiseMeters;
        }
    }
}
