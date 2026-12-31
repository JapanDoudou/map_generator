using MapGenerator.Core;
using static Assertions;

internal static class DungeonChecks
{
    internal static void Run()
    {
        var profile = new WorldProfile
        {
            Grid = new(239, 211),
            Seed = 77,
            Continents = new(3, 3),
            Connections = new() { Preset = ConnectionPreset.Partial },
            CitiesPerContinent = 2,
            Dungeons = new(2, 2)
        };
        var first = GenerationPipeline.Run(profile, threads: 1);
        var network = first.Network;
        Check(network.CaveCount == 0 && network.Dungeons.Count == 2, "MG-052 two outside");
        Check(network.Dungeons.Select(d => d.Id).SequenceEqual(["dungeon-1", "dungeon-2"]), "MG-052 stable ids");
        var occupied = new HashSet<RoadPoint>();
        var bridges = first.Terrain.Bridges.SelectMany(b => b.Axis).ToHashSet();
        foreach (var dungeon in network.Dungeons)
        {
            Check(dungeon.CaveNumber == null && first.Names.Places.ContainsKey(dungeon.Id), "MG-052 named exterior");
            var area = dungeon.Area;
            Check(area.Width == 11 && area.Height == 11 && area.Fits(profile.Grid), "MG-052 footprint");
            Check(network.Sites.All(s => SiteRanking.Compatible(area, s.Area, 1)), "MG-052 distance");
            Check(dungeon.Entrance == new RoadPoint(area.X + 5, area.Bottom - 1), "MG-052 entrance");
            for (int y = area.Y; y < area.Bottom; y++)
                for (int x = area.X; x < area.Right; x++)
                {
                    var p = new RoadPoint(x, y);
                    Check(occupied.Add(p) && !network.Cells.ContainsKey(p) && !bridges.Contains(p), "MG-052 route clearance");
                    Check(first.Terrain.Biomes.Types[x, y] > 0 && first.Terrain.Rivers.Footprint[x, y] == 0, "MG-052 dry");
                    Check(first.Entities.At(x, y).Count == 0 && !first.Entities.HasTallGrass(x, y), "MG-052 free");
                }
            Check(first.Entities.At(dungeon.Entrance.X, area.Bottom).Count == 0, "MG-052 clear approach");
        }
        foreach (int threads in new[] { 2, 4, 0 })
        {
            var next = GenerationPipeline.Run(profile, threads: threads, blockSize: 31);
            Check(network.Dungeons.SequenceEqual(next.Network.Dungeons), "MG-052 replay");
        }
        CheckProfiles(profile, first.Terrain);
    }

    private static void CheckProfiles(WorldProfile profile, NaturalTerrain terrain)
    {
        var plain = new WorldProfile { Grid = profile.Grid, Continents = profile.Continents };
        var implicitProfile = ProfileJson.Read(ProfileJson.Write(plain));
        Check(NaturalNetwork.Build(implicitProfile, terrain).Dungeons.Count == 0, "MG-052 natural preview");
        var explicitProfile = ProfileJson.Read(ProfileJson.Write(plain with { Dungeons = new(1, 1) }));
        var single = NaturalNetwork.Build(explicitProfile, terrain).Dungeons.Single();
        var bridge = new CoastalBridge(1, 2, [single.Approach, new(0, 0)]);
        var moved = NaturalNetwork.Build(explicitProfile, terrain with { Bridges = [bridge] }).Dungeons.Single();
        Check(SiteRanking.Compatible(moved.Area, new(single.Approach.X, single.Approach.Y, 1, 1), 1),
            "MG-052 reserve approach outside bridge");
        var small = new WorldProfile { Grid = new(97, 83), Seed = 77, Dungeons = new(1, 1), Terrain = new(MinimumArea: 3000) };
        Check(GenerationPipeline.Run(small).Network.Dungeons.Count == 1, "MG-052 small world");
        Reject<ArgumentException>(() => (profile with { UndergroundDungeons = 1 }).Validate(), "MG-052 missing cave");
        Reject<ArgumentException>(() => (profile with { UndergroundDungeons = -1 }).Validate(), "MG-052 negative");
        Reject<ArgumentException>(() => (profile with { Caves = new(1, 1), UndergroundDungeons = 3 }).Validate(), "MG-052 excess");
        var mixed = profile with { Caves = new(0, 1), UndergroundDungeons = 1 };
        var distribution = NaturalNetwork.Build(ProfileJson.Read(ProfileJson.Write(mixed)), terrain);
        Check(distribution.CaveCount == 1 && distribution.Dungeons.Count == 2 &&
            distribution.Dungeons.Count(d => d.CaveNumber == 1 && d.Area.Width == 3) == 1, "MG-052 mixed");
        Reject<ArgumentException>(() => NaturalNetwork.Build(plain with { Dungeons = new(int.MaxValue, int.MaxValue) }, terrain),
            "MG-052 quota overflow");
    }
}
