using System;

namespace MapGenerator.Core;

public enum CrossingKind { Bridge, Ford }
public sealed record CrossingRules(int MaxSpan, double BridgeCost, double MaxFordDepth, double FordCost = 0);
public sealed record RiverCrossing(RoadPoint Start, RoadPoint End, CrossingKind Kind, int Span, double Cost);

internal sealed class CrossingFinder
{
    private readonly RoadGrid grid;
    private readonly RoadSurface surface;
    private readonly CrossingRules rules;

    public CrossingFinder(RoadGrid grid, RoadSurface surface, CrossingRules rules)
    {
        bool negative = rules.MaxSpan < 0 || rules.BridgeCost < 0 || rules.FordCost < 0 || rules.MaxFordDepth < 0;
        if (negative || !double.IsFinite(rules.BridgeCost + rules.FordCost + rules.MaxFordDepth))
            throw new ArgumentOutOfRangeException(nameof(rules));
        this.grid = grid;
        this.surface = surface;
        this.rules = rules;
    }

    // Scan the leading edge of the road until its full footprint rests on dry land again.
    public RiverCrossing? Find(RoadPoint start, int dx, int dy)
    {
        int front = dx + dy > 0 ? surface.High : -surface.Low;
        double depth = 0, cost = 0;
        int span = 0;
        for (int step = 1; ; step++)
        {
            int x = start.X + dx * (step + front), y = start.Y + dy * (step + front);
            if ((uint)x >= grid.Grid.Width || (uint)y >= grid.Grid.Height)
                return null;
            bool wet = false;
            for (int i = surface.Low; i <= surface.High; i++)
            {
                int u = x + (dx == 0 ? i : 0), v = y + (dy == 0 ? i : 0);
                if (double.IsFinite(grid[u, v]))
                    continue;
                var tile = grid.Tile(u, v);
                if (tile.Reserved || tile.Terrain != Ground.River || step > rules.MaxSpan)
                    return null;
                depth = Math.Max(depth, tile.Depth);
                wet = true;
            }
            var end = new RoadPoint(start.X + dx * step, start.Y + dy * step);
            double center = grid[end.X, end.Y];
            cost += double.IsFinite(center) ? center : grid.Minimum;
            if (wet)
                span = step;
            else if (surface.Open(end))
            {
                if (span == 0)
                    return null;
                bool ford = depth <= rules.MaxFordDepth && rules.FordCost <= rules.BridgeCost;
                return new(start, end, ford ? CrossingKind.Ford : CrossingKind.Bridge, span,
                    cost + (ford ? rules.FordCost : rules.BridgeCost));
            }
        }
    }
}
