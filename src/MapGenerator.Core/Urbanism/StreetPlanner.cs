using System;
using System.Collections.Generic;
using System.Threading;

namespace MapGenerator.Core;

// Cardinal moves keep every entrance reachable on foot, including diagonal slopes.
// One shortest-path tree per source, O(N log N) time and O(N) space per tree.
internal sealed class StreetPlanner(CityGenerationRequest request, CancellationToken token)
{
    private readonly TileArea area = request.Area;
    private readonly HashSet<RoadPoint> streets = new();
    private readonly RandomStream random = new(request.Seed, "city.streets.v1", (ulong)request.Number);

    internal HashSet<RoadPoint> Trace(TileArea plaza)
    {
        var sources = new List<RoadPoint>();
        for (int y = plaza.Y; y < plaza.Bottom; y++)
            for (int x = plaza.X; x < plaza.Right; x++)
                sources.Add(new(x, y));
        streets.UnionWith(sources);
        var tree = Paths(sources);
        foreach (var gate in request.Gates)
        {
            if (gate.Width != 1 || !Enum.IsDefined(gate.Direction))
                throw InvalidGate(gate);
            var step = CityGenerator.Steps[(int)gate.Direction];
            var inside = new RoadPoint(gate.X - step.X, gate.Y - step.Y);
            if (!Interior(inside) || Interior(new(gate.X, gate.Y)))
                throw InvalidGate(gate);
            streets.Add(new(gate.X, gate.Y));
            Connect(tree, inside);
        }
        if (request.Profile.Streets > 0)
            Secondary(tree);
        return streets;
    }

    private ArgumentException InvalidGate(Gate gate) => new($"Ville {request.Number} · porte invalide {gate}.");

    private void Secondary(Dictionary<RoadPoint, RoadPoint> tree)
    {
        int side = area.Width;
        int Inset() => side / 6 + (int)(random.Next() % (ulong)(side / 5));
        int Along() => side / 8 + (int)(random.Next() % (ulong)(side - 2 * (side / 8)));
        RoadPoint[] corners = [
            new(area.X + Inset(), area.Y + Inset()), new(area.Right - 1 - Inset(), area.Y + Inset()),
            new(area.Right - 1 - Inset(), area.Bottom - 1 - Inset()), new(area.X + Inset(), area.Bottom - 1 - Inset())];
        for (int i = 0; i < corners.Length; i += 2)
        {
            var branch = Paths([corners[i]]);
            Connect(branch, corners[i + 1]);
            Connect(branch, corners[(i + 3) % 4]);
            Connect(tree, corners[i]);
        }
        int count = side * side * request.Profile.Streets / 40000;
        for (int i = 0; i < count; i++)
            Connect(tree, new(area.X + Along(), area.Y + Along()));
    }

    private bool Interior(RoadPoint p) =>
        p.X > area.X && p.X < area.Right - 1 && p.Y > area.Y && p.Y < area.Bottom - 1;

    private void Connect(Dictionary<RoadPoint, RoadPoint> tree, RoadPoint p)
    {
        while (true)
        {
            token.ThrowIfCancellationRequested();
            streets.Add(p);
            if (tree[p] == p)
                return;
            p = tree[p];
        }
    }

    private Dictionary<RoadPoint, RoadPoint> Paths(List<RoadPoint> roots)
    {
        var previous = new Dictionary<RoadPoint, RoadPoint>();
        var costs = new Dictionary<RoadPoint, long>();
        var pending = new PriorityQueue<RoadPoint, (long Cost, int Order)>();
        int order = 0;
        foreach (var root in roots)
        {
            previous[root] = root;
            costs[root] = 0;
            pending.Enqueue(root, (0, order++));
        }
        var heights = request.Elevation;
        while (pending.TryDequeue(out var here, out var priority))
        {
            token.ThrowIfCancellationRequested();
            if (priority.Cost != costs[here])
                continue;
            foreach (var step in CityGenerator.Steps)
            {
                RoadPoint next = new(here.X + step.X, here.Y + step.Y);
                if (!Interior(next))
                    continue;
                int rise = Math.Abs(heights[next.X, next.Y] - heights[here.X, here.Y]);
                long cost = priority.Cost + 100 + rise * request.Profile.Slope + (int)(random.Next() % 35);
                if (costs.TryGetValue(next, out long old) && old <= cost)
                    continue;
                previous[next] = here;
                costs[next] = cost;
                pending.Enqueue(next, (cost, order++));
            }
        }
        return previous;
    }
}
