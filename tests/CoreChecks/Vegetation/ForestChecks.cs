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
        Check(trees.Any(a => trees.Any(b => b.X == a.X + 3 && a.Y == b.Y)), "MG-060 contiguous trees");
        CheckPassage(trees[0].Model);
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

    private static void CheckPassage(EntityModel model)
    {
        var store = new EntityStore(new(6, 5));
        store.Add(new("left", model, 1, 3, Heading.North));
        store.Add(new("right", model, 4, 3, Heading.North));
        for (int x = 0; x < 6; x++)
            for (int y = 1; y <= 3; y++)
                Check(store.TreeBlocks2D(x, y), "MG-060 barrier");
        for (int y = 0; y < 5; y++)
            Check(!store.TreeBlocks3D(2, y) && !store.TreeBlocks3D(3, y), "MG-060 corridor");
        Check(store.TreeBlocks3D(1, 3) && store.TreeBlocks3D(4, 3), "MG-060 trunks");
        Check(!store.TreeBlocks3D(2.5, 3, 1) && store.TreeBlocks3D(2.5, 3, 1.01), "MG-060 clearance");
        Check(store.TreeBlocks3D(1, 4, 0.6), "MG-060 outside crown");
        foreach (double radius in new[] { 0, -1, double.NaN, double.PositiveInfinity })
            Reject<ArgumentOutOfRangeException>(() => store.TreeBlocks3D(0, 0, radius), "MG-060 radius");
        Reject<ArgumentOutOfRangeException>(() => store.TreeBlocks3D(double.NaN, 0), "MG-060 coordinate");
        store.Add(new("shared", model, 2, 3, Heading.North));
        store.Remove("left");
        Check(!store.TreeBlocks2D(0, 3) && store.TreeBlocks2D(1, 3), "MG-060 shared mask");
        Check(!store.TreeBlocks3D(1, 3) && store.TreeBlocks3D(2, 3), "MG-060 shared trunk");
    }

    private static WorldEntity[] Trees(GenerationResult world) =>
        world.Entities.Items.Where(e => e.Id.StartsWith("tree-", StringComparison.Ordinal)).ToArray();
}
