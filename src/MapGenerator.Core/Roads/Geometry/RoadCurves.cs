using System;
using System.Collections.Generic;

namespace MapGenerator.Core;

// For the prototype's zero-turn-cost grid. Smooth each dry stretch independently.
internal sealed class RoadCurves(RoadGrid grid, int width, int radius)
{
    private readonly RoadSurface surface = new(grid, width);

    internal RoadPath Fit(GateRoute route)
    {
        var path = route.Path;
        var axis = new List<RoadPoint>();
        double cost = 0;
        int first = 0;
        foreach (var link in path.Crossings)
        {
            int bank = first;
            while (path.Axis[bank] != link.Start)
                bank++;
            Append(first, bank);
            cost += link.Cost;
            first = bank + 1;
        }
        Append(first, path.Axis.Count - 1);
        return new(axis, cost, path.Crossings);

        void Append(int start, int end)
        {
            for (int window = radius; ; window /= 2)
            {
                var points = FitStretch(route, start, end, window);
                if (points == null)
                    continue;
                axis.AddRange(points);
                for (int i = 1; i < points.Count; i++)
                {
                    var p = points[i];
                    bool diagonal = points[i - 1].X != p.X && points[i - 1].Y != p.Y;
                    cost += grid[p.X, p.Y] * (diagonal ? Math.Sqrt(2) : 1);
                }
                return;
            }
        }
    }

    private List<RoadPoint>? FitStretch(GateRoute route, int start, int end, int window)
    {
        var raw = route.Path.Axis;
        var result = new List<RoadPoint> { raw[start] };
        for (int i = start + 1; i <= end; i++)
        {
            int r = Math.Min(window, Math.Min(i - start, end - i));
            double x = 0, y = 0;
            for (int j = i - r; j <= i + r; j++)
            {
                x += raw[j].X;
                y += raw[j].Y;
            }
            x /= 2 * r + 1;
            y /= 2 * r + 1;
            if (window > 0)
            {
                if (start == 0)
                    Align(route.From.Gate, i, window, ref x, ref y);
                if (end == raw.Count - 1)
                    Align(route.To.Gate, end - i, window, ref x, ref y);
            }
            var prev = result[^1];
            int dx = (int)Math.Round(x) - prev.X, dy = (int)Math.Round(y) - prev.Y;
            int steps = Math.Max(Math.Abs(dx), Math.Abs(dy));
            for (int k = 1; k <= steps; k++)
            {
                var next = new RoadPoint(prev.X + (int)Math.Round((double)dx * k / steps),
                    prev.Y + (int)Math.Round((double)dy * k / steps));
                if (!surface.CanStep(result[^1], next))
                {
                    if (window == 0)
                        throw new InvalidOperationException("Invalid road segment.");
                    return null;
                }
                // A one-tile trail must stay walkable even without diagonal movement.
                var last = result[^1];
                if (width == 1 && last.X != next.X && last.Y != next.Y)
                {
                    // CanStep has validated both shoulders of this diagonal.
                    result.Add(grid[last.X, next.Y] <= grid[next.X, last.Y]
                        ? new(last.X, next.Y) : new(next.X, last.Y));
                }
                result.Add(next);
            }
        }
        return result;
    }

    private static void Align(Gate gate, int distance, int radius, ref double x, ref double y)
    {
        double t = Math.Min(1, distance / (2.0 * radius));
        double blend = t * t * (3 - 2 * t);
        if (gate.Direction is Heading.North or Heading.South)
            x = double.Lerp(gate.X, x, blend);
        else
            y = double.Lerp(gate.Y, y, blend);
    }
}
