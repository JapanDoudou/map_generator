using MapGenerator.Core;
using static Assertions;

internal static class LandmarkChecks
{
    internal static void Run()
    {
        var profile = new WorldProfile
        {
            Grid = new(377, 351),
            Seed = 77,
            CitiesPerContinent = 2,
            Terrain = new(MinimumArea: 60000),
            Camps = new(1, 1)
        };
        var terrain = NaturalTerrain.Generate(profile);
        var source = terrain.Territories.Items.Values.OrderByDescending(t => t.Neighbors.Count).First();
        var rule = new FrontierRule("plain", source.Id, source.Neighbors[0], FrontierScope.Territory, BarrierKind.Event,
            ObjectiveMode.Any, [new(ObjectiveKind.CityEvent, "event")]);
        profile = profile with { Progression = new(1, source.Id, [rule]) };
        terrain = NaturalTerrain.Generate(profile);
        var baseline = NaturalNetwork.Build(profile, terrain);
        Check(baseline.Landmarks.Count == 0, "MG-120 opt-in");
        var settings = new ExplorationSettings(1, 2, 1, 12);
        var auto = NaturalNetwork.Build(profile with { Exploration = settings }, terrain);
        var origin = auto.Landmarks[0].Area;
        var point = new RuinOrigin(origin.X, origin.Y);
        settings = settings with { FixedRuins = [point] };
        profile = profile with { Exploration = settings };
        var first = GenerationPipeline.Run(ProfileJson.Read(ProfileJson.Write(profile)), threads: 1);
        var network = first.Network;
        Check(network.Landmarks.Count == 3 && network.Landmarks[0].Area == origin, "MG-120 fixed quota");
        Check(network.Landmarks.Select(s => s.Id).SequenceEqual(["ruin-1", "ruin-2", "monument-1"]), "MG-120 stable IDs");
        Check(network.Dungeons.SequenceEqual(baseline.Dungeons) && network.Camps.Count == 2, "MG-120 coexistence");
        foreach (var site in network.Landmarks)
        {
            var a = site.Area;
            int side = site.Id == "monument-1" ? 3 : 7;
            Check(a.Width == side && a.Height == side && first.Names.Places.ContainsKey(site.Id), "MG-120 named footprint");
            Check(site.Entrance == new RoadPoint(a.X + side / 2, a.Bottom - 1) &&
                site.Approach == new RoadPoint(site.Entrance.X, a.Bottom), "MG-120 access");
            foreach (var town in network.Sites)
            {
                var b = town.Area;
                int gap = Math.Max(Math.Max(a.X - b.Right, b.X - a.Right), Math.Max(a.Y - b.Bottom, b.Y - a.Bottom));
                Check(gap >= 12, "MG-120 city gap");
            }
            Check(network.Camps.All(c => SiteRanking.Compatible(a, c.Area, 1)), "MG-120 camps");
            Check(network.Dungeons.All(d => SiteRanking.Compatible(a, d.Area, 1)), "MG-120 dungeons");
            for (int y = a.Y; y <= a.Bottom; y++)
                for (int x = a.X; x < a.Right; x++)
                {
                    if (y == a.Bottom && x != site.Approach.X)
                        continue;
                    Check(!network.Cells.ContainsKey(new(x, y)) && terrain.Frontiers.Crossings.All(e =>
                        e.A != new RoadPoint(x, y) && e.B != new RoadPoint(x, y)), "MG-120 reserved");
                    Check(terrain.Biomes.Types[x, y] > 0 && terrain.Rivers.Footprint[x, y] == 0, "MG-120 dry");
                    Check(first.Entities.At(x, y).Count == 0 && !first.Entities.HasTallGrass(x, y), "MG-120 clear");
                }
        }
        foreach (int threads in new[] { 2, 4, 0 })
        {
            var next = GenerationPipeline.Run(profile, threads: threads, blockSize: 31);
            Check(network.Landmarks.SequenceEqual(next.Network.Landmarks) && network.Cells.SequenceEqual(next.Network.Cells),
                "MG-120 replay");
        }
        var many = GenerationPipeline.Run(profile with { Exploration = new(1, 0, 100, 1) });
        foreach (var mark in many.Network.Landmarks)
        {
            var south = new RoadPoint(mark.Approach.X, mark.Approach.Y + 1);
            Check(many.Terrain.Biomes.Types[south.X, south.Y] > 0 && many.Terrain.Rivers.Footprint[south.X, south.Y] == 0,
                "MG-120 south water");
            Check(many.Entities.At(south.X, south.Y).Count == 0 && !many.Entities.HasTallGrass(south.X, south.Y),
                "MG-120 south obstacle");
            Check(many.Network.Sites.All(t => SiteRanking.Compatible(t.Area, new(mark.Approach.X, mark.Approach.Y, 1, 1), 1)),
                "MG-120 shared gate");
        }
        try
        {
            Build(settings with { FixedRuins = [point, point] });
            Check(false, "MG-120 duplicate accepted");
        }
        catch (ArgumentException e)
        {
            Check(e.Message.Contains($"({point.X},{point.Y})") && e.Message.Contains("chevauchement avec une réservation"), "MG-120 conflict");
        }
        Reject<ArgumentException>(() => Build(settings with { MinimumCityGapTiles = int.MaxValue }), "MG-120 too close");
        Reject<ArgumentException>(() => Build(settings with { FixedRuins = [new(int.MaxValue, 0)] }), "MG-120 bounds");
        Reject<ArgumentException>(() => Build(settings with { Ruins = 0 }), "MG-120 fixed quota overflow");
        Reject<ArgumentException>(() => Build(settings with { Monuments = int.MaxValue }), "MG-120 impossible");
        Reject<ArgumentException>(() => Build(settings with { Monuments = 1, FixedRuins = [], MinimumCityGapTiles = int.MaxValue }),
            "MG-120 unreachable quota");
        Reject<ArgumentException>(() => Build(settings with { Version = 2 }), "MG-120 version");
        Reject<ArgumentException>(() => Build(settings with { Monuments = -1 }), "MG-120 negative");
        var wild = NaturalNetwork.Build(profile with { CitiesPerContinent = 0, Camps = null }, terrain);
        Check(wild.Dungeons.Count == 0 && wild.Landmarks.Count == 3, "MG-120 wild");

        void Build(ExplorationSettings value) => NaturalNetwork.Build(profile with { Exploration = value }, terrain);
    }
}
