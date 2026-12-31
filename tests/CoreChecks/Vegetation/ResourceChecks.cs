using MapGenerator.Core;
using static Assertions;

internal static class ResourceChecks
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
        Quotas(profile);
        var world = GenerationPipeline.Run(profile, threads: 1);
        var sites = Resources(world);
        Check(sites.Any(e => e.Model.Key == "berry"), "MG-119 berries");
        Check(sites.Any(e => e.Model.Key == "iron" && (e.Area.X / 31 != (e.Area.Right - 1) / 31 ||
            e.Area.Y / 31 != (e.Area.Bottom - 1) / 31)), "MG-119 cross-block vein");
        var paths = world.Network.Cells.Keys.Concat(world.Network.Gates).Concat(world.Terrain.Bridges.SelectMany(b => b.Axis)).ToHashSet();
        var terrain = world.Terrain;
        Check(sites.Select(e => e.Id).Distinct().Count() == sites.Length, "MG-119 unique ids");
        foreach (var item in sites)
        {
            bool berry = item.Model.Key == "berry";
            var area = item.Area;
            Check(area.Width * area.Height == (berry ? 1 : 7), "MG-119 footprint");
            for (int y = area.Y; y < area.Bottom; y++)
                for (int x = area.X; x < area.Right; x++)
                {
                    Check(world.Entities.At(x, y).SequenceEqual([item]) && !world.Entities.HasTallGrass(x, y), "MG-119 unique tile");
                    Check(!paths.Contains(new(x, y)) && terrain.Biomes.Types[x, y] != 0 &&
                        terrain.Rivers.Footprint[x, y] == 0, "MG-119 clearance");
                    double height = (terrain.Relief.Elevation[x, y] - profile.Terrain.SeaLevelMeters) /
                        (double)(profile.Terrain.MaximumMeters - profile.Terrain.SeaLevelMeters);
                    Check(berry == (height < 0.15), "MG-119 elevation");
                    if (berry)
                        Check(terrain.Biomes.Types[x, y] is 2 or 3 or 5 or 6 or 7 && terrain.Climate.Humidity[x, y] >= 35,
                            "MG-119 berry habitat");
                }
        }
        foreach (int threads in new[] { 2, 4, 0 })
            Check(sites.SequenceEqual(Resources(GenerationPipeline.Run(profile, threads: threads, blockSize: 31))), "MG-119 replay");
    }

    private static void Quotas(WorldProfile profile)
    {
        var limited = profile with { BerryBushes = 4, IronVeins = 2 };
        var json = ProfileJson.Write(limited);
        var selected = Resources(GenerationPipeline.Run(ProfileJson.Read(json), threads: 1));
        Check(selected.Count(e => e.Model.Key == "berry") == 4 && selected.Count(e => e.Model.Key == "iron") == 2, "MG-119 quotas");
        Check(selected.SequenceEqual(Resources(GenerationPipeline.Run(limited, threads: 4, blockSize: 31))), "MG-119 quota replay");
        Check(Resources(GenerationPipeline.Run(profile with { BerryBushes = 0, IronVeins = 0 })).Length == 0, "MG-119 disabled");
        foreach (string field in new[] { "ironVeins", "berryBushes" })
        {
            Reject<ArgumentOutOfRangeException>(() => ProfileJson.Read($"{{\"version\":1,\"{field}\":-1}}"), "MG-119 negative");
            Reject<System.Text.Json.JsonException>(() => ProfileJson.Read($"{{\"version\":1,\"{field}\":2147483648}}"), "MG-119 overflow");
        }
        try
        {
            GenerationPipeline.Run(profile with { IronVeins = int.MaxValue });
            Check(false, "MG-119 impossible");
        }
        catch (ArgumentException error)
        {
            Check(error.Message.Contains("ironVeins") && error.Message.Contains("2147483647") && error.Message.Contains("available"),
                "MG-119 diagnostic");
        }
    }

    private static WorldEntity[] Resources(GenerationResult world) =>
        world.Entities.Items.Where(e => e.Model.Key is "berry" or "iron").ToArray();
}
