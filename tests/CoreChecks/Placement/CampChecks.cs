using MapGenerator.Core;
using static Assertions;

internal static class CampChecks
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
            Camps = new(1, 1, 16)
        };
        var first = GenerationPipeline.Run(ProfileJson.Read(ProfileJson.Write(profile)), threads: 1);
        var network = first.Network;
        Check(network.Camps.Count == 2, "MG-053 camp count");
        var linked = network.Camps.Single(c => c.Connected);
        var isolated = network.Camps.Single(c => !c.Connected);
        Check(linked.Area.Width == 5 && isolated.Area.Width == 3, "MG-053 footprints");
        Check(network.Cells.ContainsKey(linked.Approach) && !network.Cells.ContainsKey(isolated.Approach), "MG-053 approach");
        Check(network.Cells.Values.Contains(RoadKind.Trail), "MG-053 trail");
        VerifyRoute(network, linked.Approach);
        var roads = network.Cells.Keys.Concat(first.Terrain.Bridges.SelectMany(b => b.Axis)).ToHashSet();
        foreach (var camp in network.Camps)
        {
            var area = camp.Area;
            Check(first.Names.Places.ContainsKey(camp.Id), "MG-053 named");
            Check(network.Sites.All(s => SiteRanking.Compatible(area, s.Area, 1)), "MG-053 settlement distance");
            Check(network.Dungeons.All(d => SiteRanking.Compatible(area, d.Area, 1)), "MG-053 dungeon distance");
            Check(!first.Entities.HasTallGrass(camp.Approach.X, camp.Approach.Y) &&
                first.Entities.At(camp.Approach.X, camp.Approach.Y).Count == 0, "MG-053 clear approach");
            int distance = int.MaxValue;
            for (int y = area.Y; y < area.Bottom; y++)
                for (int x = area.X; x < area.Right; x++)
                {
                    Check(first.Terrain.Biomes.Types[x, y] > 0 && first.Terrain.Rivers.Footprint[x, y] == 0, "MG-053 dry");
                    Check(first.Entities.At(x, y).Count == 0 && !first.Entities.HasTallGrass(x, y), "MG-053 clearance");
                    distance = Math.Min(distance, roads.Min(p => Math.Abs(p.X - x) + Math.Abs(p.Y - y)));
                }
            Check(camp.Connected ? distance == 1 : distance >= 16, "MG-053 road distance");
        }
        foreach (int threads in new[] { 2, 4, 0 })
        {
            var next = GenerationPipeline.Run(profile, threads: threads, blockSize: 31);
            Check(network.Camps.SequenceEqual(next.Network.Camps) && network.Cells.SequenceEqual(next.Network.Cells), "MG-053 replay");
        }
        var sparse = profile with { Camps = new(1, 1, 1000) };
        Check(NaturalNetwork.Build(sparse, first.Terrain).Camps.Count == 1, "MG-053 optional");
        Reject<ArgumentException>(() => (profile with { CitiesPerContinent = 0 }).Validate(), "MG-053 missing city");
        Reject<ArgumentException>(() => (profile with { Camps = new(-1, 0, 3) }).Validate(), "MG-053 negative");
        Reject<ArgumentException>(() => (profile with { Camps = new(0, 1, 1) }).Validate(), "MG-053 adjacent");
        Reject<ArgumentException>(() => NaturalNetwork.Build(profile with { Camps = new(int.MaxValue, 0, 2) }, first.Terrain),
            "MG-053 overflow");
    }

    private static void VerifyRoute(NaturalNetwork network, RoadPoint approach)
    {
        var queue = new Queue<RoadPoint>();
        var seen = new HashSet<RoadPoint> { approach };
        queue.Enqueue(approach);
        while (queue.TryDequeue(out var p))
        {
            if (network.Gates.Contains(p))
                return;
            for (int y = p.Y - 1; y <= p.Y + 1; y++)
                for (int x = p.X - 1; x <= p.X + 1; x++)
                {
                    var next = new RoadPoint(x, y);
                    if (network.Cells.ContainsKey(next) && seen.Add(next))
                        queue.Enqueue(next);
                }
        }
        Check(false, "MG-053 no route to a gate");
    }
}
