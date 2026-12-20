using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;

namespace MapGenerator.Core;

public sealed record CoastalBridge(int First, int Second, IReadOnlyList<RoadPoint> Axis);

public static class BridgePlanner
{
    public static IReadOnlyList<CoastalBridge> Reserve(Heightmap map, DrainageMap water, Layer<byte> footprint,
        ConnectionPlan connections, BridgeSettings settings, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        settings.Validate();
        var grid = map.Elevation.Grid;
        if (grid != water.Surface.Grid || grid != footprint.Grid || grid != map.Land.Regions.Grid)
            throw new ArgumentException("Bridges: incompatible grids.", nameof(map));
        int count = map.Land.Count;
        if (count != connections.Count || count > grid.Count)
            throw new ArgumentException("Bridges: incompatible continent count.", nameof(connections));
        if (count == 1 || connections.IsEmpty)
            return [];

        var shores = Shores(map, water, footprint, settings.MaximumRiseMeters, token);
        var occupied = new HashSet<RoadPoint>();
        var bridges = new List<CoastalBridge>();
        foreach (var rule in new[] { ConnectionRule.Required, ConnectionRule.Allowed })
            for (int first = 1; first < count; first++)
                for (int second = first + 1; second <= count; second++)
                {
                    token.ThrowIfCancellationRequested();
                    if (connections[first, second] != rule)
                        continue;
                    var axis = Nearest(shores[first], shores[second], water, occupied, settings.MaximumSpanTiles, token);
                    if (axis == null)
                    {
                        if (rule == ConnectionRule.Required)
                            throw new ArgumentException($"Pont {first}–{second} impossible. Vérifiez la portée et les accès.", nameof(connections));
                        continue;
                    }
                    occupied.UnionWith(axis);
                    bridges.Add(new(first, second, axis));
                }
        return bridges.AsReadOnly();
    }

    private static List<RoadPoint>[] Shores(Heightmap map, DrainageMap water, Layer<byte> footprint, int rise, CancellationToken token)
    {
        var dry = DryLand.Largest(map.Land, footprint, token);
        var shores = new List<RoadPoint>[map.Land.Count + 1];
        for (int i = 1; i < shores.Length; i++)
            shores[i] = [];
        for (int y = 1; y < dry.Grid.Height - 1; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 1; x < dry.Grid.Width - 1; x++)
            {
                int id = dry[x, y];
                if (id == 0)
                    continue;
                bool coast = water.IsOcean(x - 1, y) || water.IsOcean(x + 1, y) || water.IsOcean(x, y - 1) || water.IsOcean(x, y + 1);
                if (!coast)
                    continue;
                if (Open(x - 1, y) || Open(x + 1, y) || Open(x, y - 1) || Open(x, y + 1))
                    shores[id].Add(new(x, y));

                bool Open(int u, int v) => dry[u, v] == id && Math.Abs(map.Elevation[u, v] - map.Elevation[x, y]) <= rise;
            }
        }
        return shores;
    }

    // O(A * B) distances for shores of sizes A and B. Trace only candidates shorter
    // than the best valid span, each taking at most O(width + height) steps.
    private static ReadOnlyCollection<RoadPoint>? Nearest(List<RoadPoint> starts, List<RoadPoint> ends, DrainageMap water,
        HashSet<RoadPoint> occupied, int span, CancellationToken token)
    {
        long best = (long)span * span + 1;
        var trial = new List<RoadPoint>();
        RoadPoint[]? axis = null;
        foreach (var start in starts)
        {
            token.ThrowIfCancellationRequested();
            if (occupied.Contains(start))
                continue;
            foreach (var end in ends)
            {
                token.ThrowIfCancellationRequested();
                long dx = start.X - end.X, dy = start.Y - end.Y;
                long squared = dx * dx + dy * dy;
                if (squared >= best || occupied.Contains(end))
                    continue;
                trial.Clear();
                trial.Add(start);
                if (!Trace(start, end, water, occupied, trial, token))
                    continue;
                best = squared;
                axis = trial.ToArray();
            }
        }
        return axis == null ? null : Array.AsReadOnly(axis);
    }

    private static bool Trace(RoadPoint start, RoadPoint end, DrainageMap water, HashSet<RoadPoint> occupied,
        List<RoadPoint> trial, CancellationToken token)
    {
        int dx = end.X - start.X, dy = end.Y - start.Y;
        int x = start.X, y = start.Y;
        // Visit grid edges in order along the centerline. At a corner take X first.
        long nextX = Math.Abs(dy), nextY = Math.Abs(dx);
        while (true)
        {
            token.ThrowIfCancellationRequested();
            if (nextX <= nextY)
            {
                x += Math.Sign(dx);
                nextX += 2L * Math.Abs(dy);
            }
            else
            {
                y += Math.Sign(dy);
                nextY += 2L * Math.Abs(dx);
            }
            var point = new RoadPoint(x, y);
            trial.Add(point);
            if (point == end)
                return trial.Count > 2;
            if (!water.IsOcean(x, y) || occupied.Contains(point))
                return false;
        }
    }
}
