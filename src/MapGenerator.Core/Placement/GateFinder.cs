using System;
using System.Collections.Generic;

namespace MapGenerator.Core;

public enum Heading { North, East, South, West }
public readonly record struct Gate(int X, int Y, Heading Direction, int Width);

public static class GateFinder
{
    // One centered candidate per side. Test the entire lane from the central tile outwards.
    public static IReadOnlyList<Gate> Find(SiteFilter filter, TileArea site, int width, int depth)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(depth);
        var index = filter.Obstacles;
        if (!site.Fits(index.Grid))
            throw new ArgumentOutOfRangeException(nameof(site));
        int x = site.X + site.Width / 2, y = site.Y + site.Height / 2;
        int left = x - width / 2, top = y - width / 2;
        var gates = new List<Gate>(4);

        void TryGate(int gx, int gy, Heading heading, TileArea lane)
        {
            if (index.Count(lane) == 0)
                gates.Add(new(gx, gy, heading, width));
        }

        if (width <= site.Width && site.Y >= depth)
            TryGate(x, site.Y, Heading.North, new(left, site.Y - depth, width, y - site.Y + 1 + depth));
        if (width <= site.Height && index.Grid.Width - site.Right >= depth)
            TryGate(site.Right - 1, y, Heading.East, new(x, top, site.Right - x + depth, width));
        if (width <= site.Width && index.Grid.Height - site.Bottom >= depth)
            TryGate(x, site.Bottom - 1, Heading.South, new(left, y, width, site.Bottom - y + depth));
        if (width <= site.Height && site.X >= depth)
            TryGate(site.X, y, Heading.West, new(site.X - depth, top, x - site.X + 1 + depth, width));
        return gates;
    }
}
