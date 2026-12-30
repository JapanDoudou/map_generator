using MapGenerator.Core;
using static Assertions;

internal static class ForestChecks
{
    internal static void Run()
    {
        var dense = new WorldProfile
        {
            Grid = new(377, 351),
            Seed = 77,
            City = new() { Side = 32 },
            CitiesPerContinent = 2,
            Terrain = new(MinimumArea: 60000),
            Climate = new(Forest: 200)
        };
        var world = GenerationPipeline.Run(dense, threads: 1);
        var trees = Trees(world);
        Check(trees.Length > 10, "MG-058 dense forest");
        Check(Trees(GenerationPipeline.Run(dense with { Climate = new(Forest: 0) })).Length == 0, "MG-058 bare");
        Check(Trees(GenerationPipeline.Run(dense with { CitiesPerContinent = 0 })).Length > 0, "MG-058 wild");
        var terrain = world.Terrain;
        var network = world.Network;
        var blocked = network.Cells.Keys.Concat(network.Gates).Concat(terrain.Bridges.SelectMany(b => b.Axis)).ToHashSet();
        foreach (var tree in trees)
        {
            var area = tree.Area;
            Check(area.Width == 3 && area.Height == 3 && terrain.Climate.Forest[tree.X, tree.Y] > 0, "MG-058 habitat");
            Check(tree.Model.Key == (terrain.Biomes.Types[tree.X, tree.Y] switch
            {
                2 => "pine",
                3 or 5 => "oak",
                6 or 7 => "palm",
                _ => "invalid"
            }), "MG-058 species");
            for (int y = area.Y; y < area.Bottom; y++)
                for (int x = area.X; x < area.Right; x++)
                {
                    Check(!terrain.Water.IsOcean(x, y) && !terrain.Water.IsLake(x, y) &&
                        terrain.Rivers.Footprint[x, y] == 0 && !blocked.Contains(new(x, y)), "MG-058 access");
                    Check(world.Entities.At(x, y).SequenceEqual([tree]) && network.Sites.All(s =>
                        x < s.Area.X || x >= s.Area.Right || y < s.Area.Y || y >= s.Area.Bottom), "MG-058 reservation");
                }
        }
        foreach (int threads in new[] { 2, 4, 0 })
            Check(trees.SequenceEqual(Trees(GenerationPipeline.Run(dense, threads: threads, blockSize: 31))), "MG-058 replay");
    }

    private static WorldEntity[] Trees(GenerationResult world) =>
        world.Entities.Items.Where(e => e.Id.StartsWith("tree-", StringComparison.Ordinal)).ToArray();
}
