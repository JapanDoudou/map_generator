using MapGenerator.Core;
using static Assertions;

internal static class FrontierChecks
{
    internal static void Run()
    {
        var grid = new Grid(6, 3);
        var biomes = new Layer<byte>(grid);
        var heights = new Layer<short>(grid);
        var rivers = new Layer<byte>(grid);
        for (int y = 0; y < 3; y++)
        {
            biomes[0, y] = 3;
            biomes[1, y] = 5;
            biomes[5, y] = 6;
            heights[0, y] = 10;
            heights[1, y] = 131;
            heights[2, y] = 131;
        }
        biomes[2, 1] = 2;
        heights[0, 1] = 11;
        var territories = TerritoryMap.Compute(biomes, heights, new());
        var rule = new FrontierRule("pass", 1, 2, FrontierScope.Territory, BarrierKind.Geographic,
            ObjectiveMode.All, [new(ObjectiveKind.Dungeon, "crypte")]);
        var map = FrontierMap.Reserve(new(1, 1, [rule]), territories, heights, rivers, []);
        Check(map.At(new(0, 1), new(1, 1))?.Rules.Single() == rule, "MG-124 pass");
        Check(!map.AllowsRoadStep(new(1, 0), new(0, 0)), "MG-124 cliff");
        Check(!map.AllowsRoadStep(new(0, 0), new(1, 1)), "MG-124 no diagonal");
        Check(map.At(new(2, 1), new(1, 1))?.Rules.Single() == rule, "MG-124 third territory");
        var gate = rule with { Id = "gate", Scope = FrontierScope.Passage, Passage = new(0, 1, 1, 1) };
        var local = FrontierMap.Reserve(new(1, 1, [gate]), territories, heights, rivers, []);
        Check(local.At(new(1, 0), new(0, 0)) == null && local.AllowsRoadStep(new(1, 0), new(0, 0)), "MG-124 local");
        CoastalBridge Bridge(int y) => new(1, 2, [new(1, y), new(2, y), new(3, y), new(4, y), new(5, y)]);
        var events = rule with { Barrier = BarrierKind.Event };
        var plain = FrontierMap.Reserve(new(1, 1, [events, gate]), territories, heights, rivers, [Bridge(0), Bridge(2)]);
        Check(plain.Crossings.Count == 6 && plain.At(new(1, 1), new(0, 1))!.Rules.SequenceEqual([events, gate]), "MG-124 overlap");
        foreach (int y in new[] { 0, 2 })
        {
            Check(plain.At(new(5, y), new(1, y))?.Rules.Single() == events, "MG-124 second bridge");
            Check(plain.At(new(0, y), new(1, y))?.Rules.Single() == events, "MG-124 event");
        }
        rivers[0, 1] = 1;
        Reject<ArgumentException>(() => FrontierMap.Reserve(new(1, 1, [gate]), territories, heights, rivers, []), "MG-124 wet gate");
        Reject<ArgumentException>(() => FrontierMap.Reserve(new(1, 1, [rule]), territories, heights, rivers, []), "MG-124 no pass");
        Reject<OperationCanceledException>(() => FrontierMap.Reserve(new(1, 1, [rule]), territories, heights, rivers, [],
            new(true)), "MG-124 cancellation");
        Replay();
    }

    private static void Replay()
    {
        var profile = new WorldProfile
        {
            Grid = new(377, 351),
            Seed = 77,
            CitiesPerContinent = 2,
            Terrain = new(MinimumArea: 60000)
        };
        var world = GenerationPipeline.Run(profile);
        Check(world.Terrain.Frontiers.Crossings.Count == 0, "MG-124 free");
        var source = world.Terrain.Territories.Items.Values.OrderByDescending(t => t.Neighbors.Count).First();
        var rule = new FrontierRule("plain", source.Id, source.Neighbors[0], FrontierScope.Territory, BarrierKind.Event,
            ObjectiveMode.Any, [new(ObjectiveKind.CityEvent, "event")]);
        profile = profile with { Progression = new(1, source.Id, [rule]) };
        var first = GenerationPipeline.Run(profile, threads: 1);
        var crossings = first.Terrain.Frontiers.Crossings;
        Check(crossings.Count > 0, "MG-124 crossings");
        foreach (var edge in crossings)
            foreach (var p in new[] { edge.A, edge.B })
            {
                Check(!first.Network.Sites.Any(s => p.X >= s.Area.X && p.X < s.Area.Right &&
                    p.Y >= s.Area.Y && p.Y < s.Area.Bottom), "MG-124 no site");
                Check(first.Entities.At(p.X, p.Y).Count == 0 && !first.Entities.HasTallGrass(p.X, p.Y), "MG-124 no obstacle");
            }
        foreach (int threads in new[] { 2, 4, 0 })
        {
            var next = NaturalTerrain.Generate(profile, threads, 31);
            Check(crossings.Select(e => (e.A, e.B)).SequenceEqual(next.Frontiers.Crossings.Select(e => (e.A, e.B))), "MG-124 replay");
        }
    }
}
