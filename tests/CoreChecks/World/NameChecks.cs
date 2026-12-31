using MapGenerator.Core;
using static Assertions;

internal static class NameChecks
{
    internal static void Run()
    {
        var profile = new WorldProfile
        {
            Grid = new(377, 351),
            Seed = 77,
            City = new() { Side = 32 },
            CitiesPerContinent = 2,
            Terrain = new(MinimumArea: 60000),
            NameLexicon = ["Sélune"]
        };
        var world = GenerationPipeline.Run(profile);
        var names = world.Names;
        var places = world.Entities.Items.Where(e => e.Model.Key is "city" or "village" or "hotel" or "grocer" or "smith")
            .GroupBy(e => world.Terrain.Territories[e.X, e.Y]!.Id).ToArray();
        Check(places.Any(group => group.Count() > 1), "MG-129 collision fixture");
        foreach (var group in places)
        {
            int rank = 0;
            foreach (var place in group.OrderBy(e => e.Id, StringComparer.Ordinal))
            {
                rank++;
                Check(names.Places[place.Id] == (rank == 1 ? "Sélune" : $"Sélune {rank}"), "MG-129 local suffix");
            }
        }
        Check(names.Territories.Values.Distinct().Count() == world.Terrain.Territories.Items.Count, "MG-129 territories");
        Check(names.Places.Count == places.Sum(g => g.Count()) + world.Network.Dungeons.Count, "MG-129 no incidental names");
        foreach (var dungeon in world.Network.Dungeons)
            Check(names.Places.ContainsKey(dungeon.Id), "MG-052 named dungeon");
        foreach (var id in new[] { "city-1", "village-1", "hotel-1", "grocer-1", "smith-1" })
            Check(names.Places.ContainsKey(id), "MG-129 missing " + id);
        Replay(profile, world);
    }

    private static void Replay(WorldProfile profile, GenerationResult world)
    {
        var source = world.Terrain.Territories.Items.Values.OrderByDescending(t => t.Neighbors.Count).First();
        var rule = new FrontierRule("porte", source.Id, source.Neighbors[0], FrontierScope.Territory, BarrierKind.Event,
            ObjectiveMode.Any, [new(ObjectiveKind.CityEvent, "conseil")]);
        var old = profile with { NameLexicon = null, Progression = new(1, source.Id, [rule]) };
        var first = GenerationPipeline.Run(old, threads: 1);
        Check(first.Names.Territories.Count > 1 && first.Names.Places.Count > 0, "MG-129 defaults");
        foreach (int threads in new[] { 2, 4, 0 })
        {
            var next = GenerationPipeline.Run(old, threads: threads, blockSize: 31);
            Check(first.Names.Territories.SequenceEqual(next.Names.Territories) &&
                first.Names.Places.SequenceEqual(next.Names.Places), "MG-129 replay");
        }
        var changed = GenerationPipeline.Run(old with { NameLexicon = ["Sélune", "Sélune 2"] });
        Check(!changed.Names.Places.SequenceEqual(first.Names.Places), "MG-129 changed lexicon");
        Check(changed.Names.Territories.Values.Distinct().Count() == changed.Names.Territories.Count, "MG-129 suffix collision");
        Check(changed.Entities.Items.SequenceEqual(first.Entities.Items), "MG-129 unchanged entities");
        Check(changed.Network.Cells.SequenceEqual(first.Network.Cells) && changed.Network.Gates.SetEquals(first.Network.Gates),
            "MG-129 unchanged network");
        Check(changed.Terrain.Progression!.Rules.Single() == rule && changed.Terrain.Frontiers.Crossings
            .Select(c => (c.A, c.B)).SequenceEqual(first.Terrain.Frontiers.Crossings.Select(c => (c.A, c.B))), "MG-129 unchanged rules");
        for (int y = 0; y < profile.Grid.Height; y++)
            for (int x = 0; x < profile.Grid.Width; x++)
                Check(first.Terrain.Relief.Elevation[x, y] == changed.Terrain.Relief.Elevation[x, y] &&
                    first.Terrain.Territories[x, y]?.Id == changed.Terrain.Territories[x, y]?.Id, "MG-129 unchanged terrain");
    }
}
