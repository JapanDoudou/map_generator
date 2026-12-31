using System;
using System.Collections.Generic;

namespace MapGenerator.Core;

public sealed class RoadSurface
{
    private readonly RoadGrid grid;
    internal int Low { get; }
    internal int High { get; }

    public RoadSurface(RoadGrid grid, int width)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        this.grid = grid;
        Low = -width / 2;
        High = Low + width - 1;
    }

    internal bool Open(RoadPoint point)
    {
        var (x, y) = point;
        if (x < -Low || y < -Low || x >= grid.Grid.Width - High || y >= grid.Grid.Height - High)
            return false;
        for (int j = y + Low; j <= y + High; j++)
            for (int i = x + Low; i <= x + High; i++)
                if (!double.IsFinite(grid[i, j]))
                    return false;
        return true;
    }

    internal bool CanStep(RoadPoint a, RoadPoint b)
    {
        if (Math.Abs(a.X - b.X) > 1 || Math.Abs(a.Y - b.Y) > 1 || !Open(b))
            return false;
        if (grid.Frontiers?.AllowsRoadStep(a, b) == false)
            return false;
        if (a.X == b.X || a.Y == b.Y)
            return true;
        return Open(new(a.X, b.Y)) && Open(new(b.X, a.Y));
    }

    // Remove a stair step only when the diagonal and both shoulders are free.
    public IReadOnlyList<RoadPoint> Smooth(IReadOnlyList<RoadPoint> axis)
    {
        var result = new List<RoadPoint>();
        foreach (var point in axis)
        {
            if (result.Count >= 2 && CanStep(result[^2], point))
                result.RemoveAt(result.Count - 1);
            result.Add(point);
        }
        return result;
    }

    public IReadOnlySet<RoadPoint> Raster(IReadOnlyList<RoadPoint> axis) => Raster(new RoadPath(axis, 0, []));

    public IReadOnlySet<RoadPoint> Raster(RoadPath path)
    {
        var axis = path.Axis;
        int link = 0;
        var cells = new HashSet<RoadPoint>();
        for (int k = 0; k < axis.Count; k++)
        {
            var p = axis[k];
            if (k == 0 ? Open(p) : CanStep(axis[k - 1], p))
            {
                Stamp(p);
                continue;
            }
            if (k == 0 || link >= path.Crossings.Count || !Open(p))
                throw new ArgumentException("Blocked or disconnected road.", nameof(path));
            var crossing = path.Crossings[link++];
            var a = axis[k - 1];
            if (crossing.Start != a || crossing.End != p || (a.X != p.X && a.Y != p.Y))
                throw new ArgumentException("Invalid crossing.", nameof(path));
            int dx = Math.Sign(p.X - a.X), dy = Math.Sign(p.Y - a.Y);
            while (a != p)
            {
                a = new(a.X + dx, a.Y + dy);
                Stamp(a);
            }
        }
        if (link != path.Crossings.Count)
            throw new ArgumentException("Unused crossing.", nameof(path));
        return cells;

        void Stamp(RoadPoint center)
        {
            for (int j = Low; j <= High; j++)
                for (int i = Low; i <= High; i++)
                {
                    int x = center.X + i, y = center.Y + j;
                    if (!double.IsFinite(grid[x, y]) && grid.Tile(x, y) is not { Terrain: Ground.River, Reserved: false })
                        throw new ArgumentException("Blocked crossing.", nameof(path));
                    cells.Add(new(x, y));
                }
        }
    }
}
