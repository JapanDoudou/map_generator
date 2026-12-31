using MapGenerator.Core;
using static Assertions;

internal static class TerritoryChecks
{
    internal static void Run()
    {
        var grid = new Grid(5, 3);
        var types = new Layer<byte>(grid);
        var heights = new Layer<short>(grid);
        var settings = new TerrainSettings(SeaLevelMeters: 10, MaximumMeters: 110);
        byte[] biomes = [5, 5, 3, 5, 0, 5, 5, 3, 5, 0, 0, 0, 5, 0, 5];
        for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
            {
                types[x, y] = biomes[y * grid.Width + x];
                heights[x, y] = 24;
            }
        var flat = TerritoryMap.Compute(types, heights, settings);
        heights[2, 0] = 26;
        heights[3, 0] = 56;
        var map = TerritoryMap.Compute(types, heights, settings);
        Check(map.Items.Keys.Order().SequenceEqual([1, 3, 4, 13, 15]), "MG-116 stable ids and diagonal split");
        Check(map[1, 1]?.Id == 1 && map[3, 1]?.Id == 4 && map[4, 0] == null, "MG-116 separate forests");
        Check(map.Items[1].Biome == 5 && map.Items[4].Biome == 5, "MG-116 biome");
        Check(map.Items[3].Neighbors.SequenceEqual([1, 4, 13]) && map.Items[15].Neighbors.Count == 0, "MG-116 shared sides");
        foreach (int id in new[] { 1, 4, 13 })
            Check(map.Items[id].Neighbors.SequenceEqual([3]), "MG-116 reciprocal edges");
        Check(map.Items[1].Difficulty == 1 && map.Items[3].Difficulty == 2 && map.Items[4].Difficulty == 3, "MG-116 mean heights");
        Check(flat.Items[4].Difficulty == 1 && flat.Items[3].Neighbors.SequenceEqual(map.Items[3].Neighbors),
            "MG-116 raising difficulty preserves free adjacency");
        Reject<ArgumentException>(() => TerritoryMap.Compute(types, new(new Grid(1, 1)), settings), "MG-116 grids");
        Reject<OperationCanceledException>(() => TerritoryMap.Compute(types, heights, settings, new(true)), "MG-116 cancellation");
        types[4, 0] = 8;
        Reject<ArgumentException>(() => TerritoryMap.Compute(types, heights, settings), "MG-116 unknown biome");
        Replay();
    }

    private static void Replay()
    {
        var profile = new WorldProfile { Grid = new(97, 83), Seed = 77 };
        var first = NaturalTerrain.Generate(profile, 1, 17).Territories;
        foreach (int threads in new[] { 2, 4, 0 })
        {
            var next = NaturalTerrain.Generate(profile, threads, 13).Territories;
            for (int y = 0; y < profile.Grid.Height; y++)
                for (int x = 0; x < profile.Grid.Width; x++)
                    Check(first[x, y]?.Id == next[x, y]?.Id, "MG-116 replay");
            foreach (var (id, territory) in first.Items)
            {
                var other = next.Items[id];
                Check(other.Difficulty == territory.Difficulty && other.Neighbors.SequenceEqual(territory.Neighbors), "MG-116 graph replay");
            }
        }
    }
}
