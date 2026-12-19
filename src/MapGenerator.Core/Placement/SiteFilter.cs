using System;
using System.Threading;

namespace MapGenerator.Core;

public enum SiteIssue : byte { None, Outside, Water, Ridge, Slope, Reserved, NoAccess }

public sealed class SiteFilter
{
    private readonly Layer<byte> reasons;
    public ObstacleIndex Obstacles { get; }

    public SiteFilter(Grid grid, Func<int, int, SiteIssue> classify, CancellationToken token = default)
    {
        reasons = new(grid);
        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
                reasons[x, y] = (byte)classify(x, y);
        }
        Obstacles = new(reasons, token);
    }

    public SiteIssue At(int x, int y) =>
        (uint)x < reasons.Grid.Width && (uint)y < reasons.Grid.Height
            ? (SiteIssue)reasons[x, y] : SiteIssue.Outside;

    // Clear rectangles take O(1). Visit individual tiles to explain a rejection or apply a cutout.
    public SiteIssue Test(TileArea area, Layer<byte>? shape = null)
    {
        if (!area.Fits(reasons.Grid))
            return SiteIssue.Outside;
        if (shape != null && (shape.Grid.Width != area.Width || shape.Grid.Height != area.Height))
            throw new ArgumentException("Mask dimensions must match the footprint.", nameof(shape));
        if (shape == null && Obstacles.Count(area) == 0)
            return SiteIssue.None;

        bool occupied = false;
        for (int y = 0; y < area.Height; y++)
            for (int x = 0; x < area.Width; x++)
            {
                if (shape != null && shape[x, y] == 0)
                    continue;
                occupied = true;
                var reason = At(area.X + x, area.Y + y);
                if (reason != SiteIssue.None)
                    return reason;
            }
        if (!occupied)
            throw new ArgumentException("Empty footprint.", nameof(shape));
        return SiteIssue.None;
    }
}
