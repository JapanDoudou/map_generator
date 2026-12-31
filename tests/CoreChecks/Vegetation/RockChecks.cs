using MapGenerator.Core;
using static Assertions;

internal static class RockChecks
{
    internal static void Run()
    {
        var profile = new WorldProfile
        {
            Grid = new(377, 351),
            Seed = 77,
            CitiesPerContinent = 2,
            Terrain = new(MinimumArea: 60000)
        };
        var world = GenerationPipeline.Run(profile, threads: 1);
        var rocks = Rocks(world);
        Check(rocks.Any(r => r.Model.Key == "rock"), "MG-118 isolated rock");
        Check(rocks.Any(r => r.Model.Key == "outcrop" && (r.Area.X / 31 != (r.Area.Right - 1) / 31 ||
            r.Area.Y / 31 != (r.Area.Bottom - 1) / 31)), "MG-118 cross-block formation");
        var paths = world.Network.Cells.Keys.Concat(world.Network.Gates).Concat(world.Terrain.Bridges.SelectMany(b => b.Axis)).ToHashSet();
        Check(paths.Count > 0, "MG-118 required passage");
        foreach (var rock in rocks)
        {
            var area = rock.Area;
            double height = (world.Terrain.Relief.Elevation[rock.X, rock.Y] - profile.Terrain.SeaLevelMeters) /
                (double)(profile.Terrain.MaximumMeters - profile.Terrain.SeaLevelMeters);
            Check(height >= 0.15 && area.Width * area.Height == (height >= 0.30 ? 15 : 1), "MG-118 elevation");
            for (int y = area.Y; y < area.Bottom; y++)
                for (int x = area.X; x < area.Right; x++)
                {
                    Check(world.Entities.RockBlocks2D(x, y) && world.Entities.RockBlocks3D(x, y), "MG-118 solid");
                    Check(world.Entities.At(x, y).SequenceEqual([rock]) && !world.Entities.HasTallGrass(x, y), "MG-118 unique");
                    Check(!paths.Contains(new(x, y)) && world.Terrain.Biomes.Types[x, y] != 0 &&
                        world.Terrain.Rivers.Footprint[x, y] == 0, "MG-118 clearance");
                }
        }
        foreach (var point in paths)
            Check(!world.Entities.RockBlocks2D(point.X, point.Y) && !world.Entities.RockBlocks3D(point.X, point.Y),
                "MG-118 passable");
        var sample = rocks.First(r => r.Model.Key == "outcrop") with { X = 31, Y = 31 };
        var store = new EntityStore(profile.Grid);
        store.Add(sample);
        int edge = sample.Area.Right;
        Check(!store.RockBlocks3D(edge, 31, 0.5) && store.RockBlocks3D(edge, 31, 0.51), "MG-118 tangent");
        Check(!store.RockBlocks3D(edge, sample.Area.Bottom, 0.7), "MG-118 corner");
        Reject<ArgumentOutOfRangeException>(() => store.RockBlocks3D(0, 0, -1), "MG-118 radius");
        Check(store.Remove(sample.Id) && !store.RockBlocks2D(31, 31) && !store.RockBlocks3D(31, 31), "MG-118 remove");
        foreach (int threads in new[] { 2, 4, 0 })
            Check(rocks.SequenceEqual(Rocks(GenerationPipeline.Run(profile, threads: threads, blockSize: 31))), "MG-118 replay");
    }

    private static WorldEntity[] Rocks(GenerationResult world) =>
        world.Entities.Items.Where(e => e.Model.Key is "rock" or "outcrop").ToArray();
}
