using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace MapGenerator.Core;

public sealed record FrontierCrossing(RoadPoint A, RoadPoint B, IReadOnlyList<FrontierRule> Rules)
{
    public bool Geographic => Rules.Any(rule => rule.Barrier == BarrierKind.Geographic);
}

public sealed class FrontierMap
{
    private const int MaximumRiseMeters = 120;
    private readonly Dictionary<(RoadPoint, RoadPoint), FrontierCrossing> gates = new();
    private readonly HashSet<(RoadPoint, RoadPoint)> cliffs = new();
    private readonly HashSet<RoadPoint> reserved = new();
    private readonly List<FrontierCrossing> crossings = new();

    private FrontierMap() => Crossings = crossings.AsReadOnly();

    internal static FrontierMap Empty { get; } = new();
    public IReadOnlyList<FrontierCrossing> Crossings { get; }
    public FrontierCrossing? At(RoadPoint a, RoadPoint b) => gates.GetValueOrDefault(Key(a, b));
    internal bool Reserved(int x, int y) => reserved.Contains(new(x, y));

    private static (RoadPoint, RoadPoint) Key(RoadPoint a, RoadPoint b) =>
        a.Y < b.Y || (a.Y == b.Y && a.X < b.X) ? (a, b) : (b, a);

    // Check physical constraints only. Cross a gate head-on, never by cutting its corner.
    public bool AllowsRoadStep(RoadPoint a, RoadPoint b)
    {
        if (Math.Abs((long)a.X - b.X) > 1 || Math.Abs((long)a.Y - b.Y) > 1)
            return false;
        if (a.X == b.X || a.Y == b.Y)
            return !cliffs.Contains(Key(a, b));
        var left = new RoadPoint(a.X, b.Y);
        var right = new RoadPoint(b.X, a.Y);
        return Clear(a, left) && Clear(a, right) && Clear(left, b) && Clear(right, b);

        bool Clear(RoadPoint p, RoadPoint q) => !cliffs.Contains(Key(p, q)) && At(p, q) == null;
    }

    // One scan in world order. Only dry inter-territory contacts and bridges need rule matching.
    public static FrontierMap Reserve(ProgressionSettings settings, TerritoryMap territories, Layer<short> heights,
        Layer<byte> rivers, IReadOnlyList<CoastalBridge> bridges, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        var grid = heights.Grid;
        if (grid != rivers.Grid || grid != territories.Grid)
            throw new ArgumentException("Frontiers: incompatible layer dimensions.");
        settings.Validate(grid);
        if (settings.Rules.Count == 0)
            return Empty;
        var map = new FrontierMap();
        var connected = new HashSet<string>(StringComparer.Ordinal);
        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
            {
                if (territories.IdAt(x, y) == 0 || rivers[x, y] != 0)
                    continue;
                if (x + 1 < grid.Width)
                    Visit(new(x, y), new(x + 1, y), false);
                if (y + 1 < grid.Height)
                    Visit(new(x, y), new(x, y + 1), false);
            }
        }
        foreach (var bridge in bridges)
        {
            token.ThrowIfCancellationRequested();
            Visit(bridge.Axis[0], bridge.Axis[^1], true);
        }
        foreach (var rule in settings.Rules)
            if (!connected.Contains(rule.Id))
                throw rule.Invalid($"aucun franchissement praticable entre {rule.Source} et {rule.Target}");
        return map;

        void Visit(RoadPoint a, RoadPoint b, bool bridge)
        {
            int from = territories.IdAt(a.X, a.Y), to = territories.IdAt(b.X, b.Y);
            if (from == to || to == 0 || from == 0)
                return;
            if (rivers[a.X, a.Y] != 0 || rivers[b.X, b.Y] != 0)
                return;
            List<FrontierRule>? rules = null;
            foreach (var rule in settings.Rules)
            {
                token.ThrowIfCancellationRequested();
                if (rule.Covers(from, to, a, b))
                    (rules ??= []).Add(rule);
            }
            if (rules == null)
                return;
            map.reserved.Add(a);
            map.reserved.Add(b);
            var crossing = new FrontierCrossing(a, b, rules.AsReadOnly());
            if (!bridge && crossing.Geographic && Math.Abs(heights[a.X, a.Y] - heights[b.X, b.Y]) > MaximumRiseMeters)
            {
                map.cliffs.Add(Key(a, b));
                return;
            }
            map.crossings.Add(crossing);
            map.gates.Add(Key(a, b), crossing);
            foreach (var rule in rules)
                if (rule.Source == from || rule.Source == to)
                    connected.Add(rule.Id);
        }
    }
}
