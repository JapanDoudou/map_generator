using MapGenerator.Core;
using static Assertions;

internal static class RouteChecks
{
    internal static void Run()
    {
        MG_020();
        MG_021();
        MG_022();
        MG_023();
        MG_024();
    }

    private static void MG_020()
    {
        var costs = new RoadGrid(new Grid(7, 1), (x, y) => x switch
        {
            1 => new(Forest: true),
            2 => new(Grade: 0.5),
            3 => new(Grade: 1.01),
            4 => new(Ground.Ridge),
            5 => new(Ground.River),
            6 => new(Reserved: true),
            _ => new()
        }, new RoadWeights(Base: 2, Clearing: 3, Slope: 8, MaxGrade: 1));
        Check(costs[0, 0] == 2 && costs[1, 0] == 5 && costs[2, 0] == 4, "MG-020 costs");
        Check(Enumerable.Range(3, 4).All(x => double.IsPositiveInfinity(costs[x, 0])), "MG-020 blocked");
        Reject<ArgumentOutOfRangeException>(() => _ = new RoadGrid(new Grid(1, 1), (_, _) => new(), new(Base: -1)), "MG-020 negative");
    }

    private static void MG_021()
    {
        var blocked = new RoadGrid(new(2, 2), (x, y) => new(Reserved: x != y));
        Check(RoadSearch.Find(blocked, new(0, 0), new(1, 1)) == null, "MG-021 corner");
        foreach (int turn in new[] { 0, 2, 7 })
        {
            var grid = new RoadGrid(new(6, 5), (x, y) => new(Forest: y == 2, Reserved: x == 2 && y < 3));
            var path = RoadSearch.Find(grid, new(0, 0), new(5, 4), turn)!;
            Check(Math.Abs(path.Cost - Dijkstra(grid, turn)) < 1e-8, "MG-021 optimum");
            Check(path.Axis.SequenceEqual(RoadSearch.Find(grid, new(0, 0), new(5, 4), turn)!.Axis), "MG-021 repeat");
        }
        Reject<OperationCanceledException>(() => RoadSearch.Find(blocked, new(0, 0), new(1, 1), token: new(true)), "MG-021 cancel");

        static double Dijkstra(RoadGrid grid, int turn)
        {
            var queue = new PriorityQueue<(int x, int y, int dx, int dy), double>();
            var done = new HashSet<(int, int, int, int)>();
            queue.Enqueue((0, 0, 0, 0), 0);
            while (queue.TryDequeue(out var state, out double cost))
            {
                if (!done.Add(state))
                    continue;
                var (x, y, px, py) = state;
                if (x == 5 && y == 4)
                    return cost;
                for (int i = Math.Max(0, x - 1); i <= Math.Min(5, x + 1); i++)
                    for (int j = Math.Max(0, y - 1); j <= Math.Min(4, y + 1); j++)
                    {
                        int dx = i - x, dy = j - y;
                        if ((dx, dy) == (0, 0) || !double.IsFinite(grid[i, j] + grid[x, j] + grid[i, y]))
                            continue;
                        double bend = (px, py) == (0, 0) || (px, py) == (dx, dy) ? 0 : turn;
                        queue.Enqueue((i, j, dx, dy), cost + bend + Math.Sqrt(dx * dx + dy * dy) * grid[i, j]);
                    }
            }
            throw new InvalidOperationException();
        }
    }

    private static void MG_022()
    {
        var grid = new RoadGrid(new(12, 6), (_, _) => new());
        RoadAccess close = new(new(3, 1, Heading.East, 3), 10);
        RoadAccess far = new(new(0, 1, Heading.East, 3), 1);
        RoadAccess end = new(new(10, 1, Heading.West, 3), 2);
        var route = GateRouter.Connect(grid, [close, far], [end])!;
        Check(route.From == far && route.To == end && route.Cost == 13, "MG-022 total");
        Check(GateRouter.Connect(grid, [], [end]) == null, "MG-022 no gates");
        Reject<ArgumentOutOfRangeException>(() => GateRouter.Connect(grid, [far with { InternalCost = -1 }], [end]), "MG-022 cost");
    }

    private static void MG_023()
    {
        var gap = new RoadGrid(new(9, 9), (x, y) => new(Reserved: x == 4 && y != 3 && y != 4));
        Check(RoadSearch.Find(gap, new(1, 4), new(7, 4)) != null &&
            RoadSearch.Find(gap, new(1, 4), new(7, 4), width: 3) == null, "MG-023 choke");
        var grid = new RoadGrid(new(10, 10), (x, y) => new(Reserved: x == 5 && y == 5));
        var path = RoadSearch.Find(grid, new(1, 5), new(8, 5), width: 3)!;
        var road = new RoadSurface(grid, 3);
        var smooth = road.Smooth(path.Axis);
        var cells = road.Raster(smooth);
        Check(cells.Contains(new(0, 5)) && cells.Contains(new(9, 5)) &&
            cells.All(p => double.IsFinite(grid[p.X, p.Y])), "MG-023 safe");
        Check(road.Smooth([new(1, 1), new(2, 1), new(2, 2)]).Count == 2, "MG-023 shortcut");
        Reject<ArgumentOutOfRangeException>(() => _ = new RoadSurface(grid, 0), "MG-023 invalid");
    }

    private static void MG_024()
    {
        RoadGrid River(double depth, bool blocked = false) => new(new(11, 9), (x, y) =>
            new(x is 4 or 5 && y < 7 ? Ground.River : Ground.Land, Reserved: blocked && x == 6, Depth: depth));
        RoadPath? Cross(RoadGrid grid, int span, int width = 1) =>
            RoadSearch.Find(grid, new(1, 3), new(9, 3), width: width, crossings: new(span, 2, 0.5));
        var deep = River(2);
        var bridge = Cross(deep, 2, 3)!;
        Check(bridge.Crossings.Single().Kind == CrossingKind.Bridge && bridge.Cost == 10, "MG-024 bridge");
        var deck = new RoadSurface(deep, 3).Raster(bridge);
        Check(deck.Count(p => deep.Tile(p.X, p.Y).Terrain == Ground.River) == 6, "MG-024 water");
        Check(Cross(River(0.25), 2)!.Crossings.Single().Kind == CrossingKind.Ford, "MG-024 ford");
        var detour = RoadSearch.Find(deep, new(1, 3), new(9, 3))!;
        Check(detour.Axis.Any(p => p.Y == 7) && detour.Cost > bridge.Cost &&
            Cross(deep, 1)!.Cost == detour.Cost, "MG-024 detour");
        Check(Cross(River(2, true), 2) == null, "MG-024 bank");
        var demo = SampleRoad.Build(SampleMap.Create());
        Check(demo.Path.Crossings.Single().Kind == CrossingKind.Bridge && demo.Width == 3, "MG-024 demo");
    }
}
