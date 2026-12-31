using System;
using System.Threading;

namespace MapGenerator.Core;

public enum CoastKind
{
    None,
    Cliff,
    Beach,
    Landing
}

public sealed class CoastMap
{
    private const int MaximumRiseMeters = 40;
    private readonly Layer<byte> kinds;

    private CoastMap(Grid grid) => kinds = new(grid);

    public CoastKind this[int x, int y] => (CoastKind)kinds[x, y];

    // Natural access to the first inland tile, before reservations and obstacles.
    public bool CanLand(int x, int y) => this[x, y] == CoastKind.Landing;

    // O(width * height), one byte per tile. The ocean surface sets the local datum.
    public static CoastMap Compute(Layer<short> heights, DrainageMap water, Layer<byte> riverFootprint,
        CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        var grid = heights.Grid;
        if (grid != water.Surface.Grid || grid != riverFootprint.Grid)
            throw new ArgumentException("Coast: incompatible layer dimensions.");
        var result = new CoastMap(grid);
        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
            {
                if (!Dry(x, y) || SeaLevel(x, y) is not short sea)
                    continue;
                int height = heights[x, y];
                if (height - sea > MaximumRiseMeters)
                {
                    result.kinds[x, y] = (byte)CoastKind.Cliff;
                    continue;
                }
                bool exit = Inland(x - 1, y, height) || Inland(x + 1, y, height)
                    || Inland(x, y - 1, height) || Inland(x, y + 1, height);
                result.kinds[x, y] = (byte)(exit ? CoastKind.Landing : CoastKind.Beach);
            }
        }
        return result;

        bool Inside(int x, int y) => (uint)x < grid.Width && (uint)y < grid.Height;

        bool Dry(int x, int y) => water.Kind[x, y] == DrainageMap.Dry && riverFootprint[x, y] == 0;

        short? Ocean(int x, int y) => Inside(x, y) && water.IsOcean(x, y) ? water.Surface[x, y] : null;

        short? SeaLevel(int x, int y) => Ocean(x - 1, y) ?? Ocean(x + 1, y) ?? Ocean(x, y - 1) ?? Ocean(x, y + 1);

        bool Inland(int x, int y, int height) => Inside(x, y) && Dry(x, y) &&
            Math.Abs(heights[x, y] - height) <= MaximumRiseMeters && SeaLevel(x, y) == null;
    }
}
