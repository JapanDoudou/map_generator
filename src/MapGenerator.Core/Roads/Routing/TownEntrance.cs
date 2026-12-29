using System;
using System.Collections.Generic;

namespace MapGenerator.Core;

internal sealed record TownEntrance(RoadPoint Center, Gate Threshold, RoadAccess Access)
{
    internal static TownEntrance From(Settlement site, Gate gate, int width)
    {
        var a = site.Area;
        var entry = Create(a.X + a.Width / 2, a.Y + a.Height / 2, a.Width, gate.Direction, width);
        if (width > gate.Width || entry.Threshold.X != gate.X || entry.Threshold.Y != gate.Y)
            throw new ArgumentException("Gate does not fit the approach.", nameof(gate));
        return entry;
    }

    internal static TownEntrance Create(int x, int y, int size, Heading side, int width)
    {
        var (dx, dy) = side switch
        {
            Heading.North => (0, -1),
            Heading.South => (0, 1),
            Heading.West => (-1, 0),
            Heading.East => (1, 0),
            _ => throw new ArgumentOutOfRangeException(nameof(side))
        };
        int edge = dx + dy > 0 ? (size - 1) / 2 : size / 2;
        int approach = edge + 1 + width / 2;
        Gate At(int distance) => new(x + dx * distance, y + dy * distance, side, width);
        return new(new(x, y), At(edge), new(At(approach), approach));
    }

    internal void Connect(Dictionary<RoadPoint, RoadKind> cells, HashSet<RoadPoint> gates, RoadKind kind, bool stopAtGate = false)
    {
        int dx = Math.Sign(Threshold.X - Center.X), dy = Math.Sign(Threshold.Y - Center.Y);
        var start = stopAtGate ? new RoadPoint(Threshold.X, Threshold.Y) : Center;
        for (var p = start; p != Access.Point; p = new(p.X + dx, p.Y + dy))
            for (int i = -Threshold.Width / 2; i < (Threshold.Width + 1) / 2; i++)
            {
                RoadPoint pixel = new(p.X + dy * i, p.Y + dx * i);
                cells.TryAdd(pixel, kind);
                if (p.X == Threshold.X && p.Y == Threshold.Y)
                    gates.Add(pixel);
            }
    }
}
