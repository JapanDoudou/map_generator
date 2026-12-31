using MapGenerator.Core;
using static Assertions;

internal static class GrassChecks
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
        foreach (int value in new[] { -1, 101 })
            Reject<ArgumentOutOfRangeException>(() => (profile with { TallGrassPercent = value }).Validate(), "MG-059 bounds");
        var world = GenerationPipeline.Run(profile, threads: 1);
        var full = GenerationPipeline.Run(profile with { TallGrassPercent = 100 });
        var bare = GenerationPipeline.Run(profile with { TallGrassPercent = 0 });
        var network = world.Network;
        var terrain = world.Terrain;
        Check(network.Cells.Values.Contains(RoadKind.Track), "MG-059 track fixture");
        var paths = network.Cells.Keys.Concat(network.Gates).Concat(terrain.Bridges.SelectMany(b => b.Axis)).ToHashSet();
        foreach (var dungeon in network.Dungeons)
        {
            var area = dungeon.Area;
            for (int y = area.Y; y < area.Bottom; y++)
                for (int x = area.X; x < area.Right; x++)
                    paths.Add(new(x, y));
            paths.Add(new(area.X + area.Width / 2, area.Bottom));
        }
        int eligible = 0, covered = 0, neighbors = 0;
        var grid = profile.Grid;
        for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
            {
                bool free = terrain.Biomes.Types[x, y] is 2 or 3 or 5 or 6 or 7 &&
                    terrain.Rivers.Footprint[x, y] == 0 && !paths.Contains(new(x, y)) &&
                    world.Entities.At(x, y).Count == 0;
                if (free)
                    eligible++;
                Check(full.Entities.HasTallGrass(x, y) == free, "MG-059 saturated access");
                Check(!bare.Entities.HasTallGrass(x, y), "MG-059 bare");
                if (!world.Entities.HasTallGrass(x, y))
                    continue;
                Check(free, "MG-059 clearance");
                covered++;
                if (x > 0 && world.Entities.HasTallGrass(x - 1, y))
                    neighbors++;
            }
        Check(covered > 100 && covered == eligible * 12 / 100, "MG-059 default quota");
        Check(neighbors > covered / 2, "MG-059 patches");
        foreach (int threads in new[] { 2, 4, 0 })
        {
            var replay = GenerationPipeline.Run(profile, threads: threads, blockSize: 31);
            for (int y = 0; y < grid.Height; y++)
                for (int x = 0; x < grid.Width; x++)
                    Check(world.Entities.HasTallGrass(x, y) == replay.Entities.HasTallGrass(x, y), "MG-059 replay");
        }
    }
}
