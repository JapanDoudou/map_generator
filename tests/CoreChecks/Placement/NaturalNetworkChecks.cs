using MapGenerator.Core;
using static Assertions;

internal static class NaturalNetworkChecks
{
    internal static void Run()
    {
        foreach (ulong seed in new ulong[] { 77, 78 })
        {
            var profile = new WorldProfile
            {
                Seed = seed,
                Grid = new(239, 211),
                Continents = new(3, 3),
                CitiesPerContinent = 2,
                VillageOverrides = new() { [2] = new(0, 0), [3] = new(2, 2) },
                Connections = new() { Preset = ConnectionPreset.Partial }
            };
            NaturalNetwork? baseline = null;
            foreach (int threads in new[] { 1, 2, 4, 0 })
            {
                var terrain = NaturalTerrain.Generate(profile, threads, threads == 2 ? 31 : 64);
                var network = NaturalNetwork.Build(profile, terrain);
                Check(terrain.Bridges.Count == 1, "MG-045 landing fixture");
                Verify(terrain, network);
                baseline ??= network;
                Check(network.Sites.Select(s => s.Area).SequenceEqual(baseline.Sites.Select(s => s.Area)) &&
                    network.Gates.SetEquals(baseline.Gates) && network.Cells.SequenceEqual(baseline.Cells), "MG-045 deterministic");
                if (threads != 1)
                    continue;
                var alone = profile with { CitiesPerContinent = 1, VillageOverrides = new(), Villages = new(0, 0) };
                Check(NaturalNetwork.Build(alone, terrain).Sites.Count == 3, "MG-045 lone city");
                Reject<ArgumentException>(() => NaturalNetwork.Build(profile with { Grid = new(100, 100) }, terrain), "MG-045 mismatch");
                Check(NaturalNetwork.Build(profile with { CitiesPerContinent = 0 }, terrain).Sites.Count == 0, "MG-045 disabled");
                Reject<OperationCanceledException>(() => NaturalNetwork.Build(profile, terrain, new(true)), "MG-045 cancel");
                Reject<ArgumentException>(() => NaturalNetwork.Build(profile with { Villages = new(int.MaxValue, int.MaxValue) }, terrain), "MG-045 quota");
                Reject<ArgumentException>(() => NaturalNetwork.Build(profile with { MemoryBudgetBytes = 1 }, terrain), "MG-045 budget");
                for (int y = 0; y < profile.Grid.Height; y++)
                    for (int x = 0; x < profile.Grid.Width; x++)
                        terrain.Rivers.Footprint[x, y] = 1;
                try
                {
                    NaturalNetwork.Build(profile, terrain);
                    throw new InvalidOperationException("MG-045 no dry land");
                }
                catch (ArgumentException error)
                {
                    Check(error.ParamName == "settlements" && error.Message.Contains("Continent 1", StringComparison.Ordinal),
                        "MG-045 diagnostic");
                }
            }
        }
    }

    private static void Verify(NaturalTerrain terrain, NaturalNetwork network)
    {
        var regions = terrain.Relief.Land.Regions;
        var occupied = new HashSet<RoadPoint>();
        var footprint = terrain.Rivers.Footprint;
        foreach (var site in network.Sites)
        {
            var a = site.Area;
            int id = regions[a.X, a.Y];
            for (int y = a.Y; y < a.Bottom; y++)
                for (int x = a.X; x < a.Right; x++)
                {
                    Check(id > 0 && regions[x, y] == id && footprint[x, y] == 0 && !terrain.Water.IsLake(x, y), "MG-045 dry");
                    Check(occupied.Add(new(x, y)), "MG-045 overlap");
                }
            Check(network.Cells.ContainsKey(new(a.X + a.Width / 2, a.Y + a.Height / 2)), "MG-045 center");
            Check(site.Gates.Any(g => network.Gates.Contains(new(g.X, g.Y))), "MG-045 gate");
        }
        foreach (var point in network.Cells.Keys)
            Check(regions[point.X, point.Y] > 0 && footprint[point.X, point.Y] == 0, "MG-045 road water");
        foreach (var bridge in terrain.Bridges)
            foreach (var end in new[] { bridge.Axis[0], bridge.Axis[^1] })
                Check(!occupied.Contains(end) && network.Cells.ContainsKey(end), "MG-045 bridge");
        ReadOnlySpan<int> expectedVillages = [1, 0, 2];
        for (int id = 1; id <= 3; id++)
        {
            var sites = network.Sites.Where(s => regions[s.Area.X, s.Area.Y] == id).ToArray();
            Check(sites.Count(s => s.Kind == SettlementKind.City) == 2, "MG-045 cities");
            Check(sites.Count(s => s.Kind == SettlementKind.Village) == expectedVillages[id - 1], "MG-045 villages");
            var cells = network.Cells.Keys.Where(p => regions[p.X, p.Y] == id).ToHashSet();
            var queue = new Queue<RoadPoint>();
            queue.Enqueue(cells.First());
            while (queue.TryDequeue(out var p))
            {
                if (!cells.Remove(p))
                    continue;
                for (int y = p.Y - 1; y <= p.Y + 1; y++)
                    for (int x = p.X - 1; x <= p.X + 1; x++)
                        if (cells.Contains(new(x, y)))
                            queue.Enqueue(new(x, y));
            }
            Check(cells.Count == 0, "MG-045 access");
        }
    }
}
