using MapGenerator.Core;

internal static class StreetChecks
{
    internal static void Run()
    {
        var heights = new Layer<short>(new(90, 79));
        var request = new CityGenerationRequest(new(), 77, 3, new(5, 6, 64, 64), heights,
            [new(5, 38, Heading.West, 1), new(37, 69, Heading.South, 1)]);
        var plan = CityGenerator.Generate(request);
        var reached = new HashSet<RoadPoint> { new(plan.Plaza.X, plan.Plaza.Y) };
        var pending = new Queue<RoadPoint>(reached);
        while (pending.TryDequeue(out var p))
            foreach (var (dx, dy) in new[] { (0, 1), (0, -1), (1, 0), (-1, 0) })
            {
                RoadPoint q = new(p.X + dx, p.Y + dy);
                if (plan.Streets.Contains(q) && reached.Add(q))
                    pending.Enqueue(q);
            }
        Check(reached.SetEquals(plan.Streets) && request.Gates.All(g => reached.Contains(new(g.X, g.Y))));
        Check(reached.All(p => p.X >= 5 && p.Y >= 6 && p.X < 69 && p.Y < 70));
        Check(plan.Blocks.Count > 1 && plan.Blocks.Sum(b => b.Count) + reached.Count == plan.Footprint.Count);
        Check(plan.Footprint.Count < 4096 && plan.Footprint.SetEquals(plan.Blocks.SelectMany(b => b).Concat(reached)));
        Check(reached.SetEquals(CityGenerator.Generate(request).Streets));
        Check(!reached.SetEquals(CityGenerator.Generate(request with { Seed = 88 }).Streets));
        for (int y = 7; y < 69; y++)
            if (y != 28)
                heights[20, y] = 1000;
        var sparse = request with { Profile = new() { Streets = 0 } };
        Check(CityGenerator.Generate(sparse).Streets.Contains(new(20, 28)));
        Check(!CityGenerator.Generate(sparse with { Profile = new() { Streets = 0, Slope = 0 } }).Streets.Contains(new(20, 28)));
        try
        { CityGenerator.Generate(request with { Gates = [new(8, 8, Heading.West, 1)] }); }
        catch (ArgumentException) { return; }
        throw new InvalidOperationException("MG-048 invalid gate");
    }

    private static void Check(bool success)
    {
        if (!success)
            throw new InvalidOperationException("MG-048 street regression");
    }
}
