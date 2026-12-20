using MapGenerator.Core;
using static Assertions;

internal static class BridgeChecks
{
    internal static void Run()
    {
        var grid = new Grid(10, 5);
        var regions = new Layer<int>(grid);
        var heights = new Layer<short>(grid);
        var footprint = new Layer<byte>(grid);
        foreach (int x in new[] { 1, 2, 3, 6, 7, 8 })
        {
            regions[x, 2] = x < 5 ? 1 : 2;
            heights[x, 2] = (short)(x == 2 ? 15 : 10);
        }
        var map = new Heightmap(new(2, regions), heights);
        var water = PriorityFlood.Compute(heights, 0);
        var mandatory = new ConnectionSettings { Preset = ConnectionPreset.Connected }.Resolve(2);
        var optional = new ConnectionSettings { Pairs = [new(1, 2, ConnectionRule.Allowed)] }.Resolve(2);
        IReadOnlyList<CoastalBridge> Plan(ConnectionPlan rules, int span, int rise = 5, CancellationToken token = default) =>
            BridgePlanner.Reserve(map, water, footprint, rules, new(span, rise), token);
        var bridge = Plan(mandatory, 3).Single();
        Check(bridge.First == 1 && bridge.Second == 2, "MG-044 pair");
        Check(bridge.Axis.SequenceEqual(Enumerable.Range(3, 4).Select(x => new RoadPoint(x, 2))), "MG-044 shortest axis");
        Check(water.IsOcean(4, 2) && regions[4, 2] == 0 && heights[4, 2] == 0, "MG-044 preserve water");
        Check(LandComponents.Count(heights, new(3)) == new LandCount(2, 0), "MG-044 separate land");
        Reject<ArgumentException>(() => Plan(mandatory, 2), "MG-044 mandatory reach");
        Check(Plan(optional, 2).Count == 0 && Plan(optional, 3).Count == 1, "MG-044 optional reach");
        Check(Plan(optional, 3, 4).Count == 0, "MG-044 rise");
        Check(Plan(new ConnectionSettings().Resolve(2), 3).Count == 0, "MG-044 isolated");
        Reject<OperationCanceledException>(() => Plan(mandatory, 3, token: new(true)), "MG-044 cancellation");
        footprint[3, 2] = 1;
        Check(Plan(optional, 8).Count == 0, "MG-044 no crossing on a river");
        footprint[3, 2] = 0;
        footprint[2, 2] = 1;
        Check(Plan(optional, 8).Count == 0, "MG-044 no isolated landing");
        foreach (var invalid in new BridgeSettings[] { new(0), new(1, -1), new(1, 65536) })
            Reject<ArgumentException>(() => new WorldProfile { Bridges = invalid }.Validate(), "MG-044 settings");
        Replay();
    }

    private static void Replay()
    {
        var profile = new WorldProfile
        {
            Grid = new(97, 83),
            Seed = 77,
            Continents = new(2, 2),
            Connections = new() { Preset = ConnectionPreset.Connected }
        };
        var first = NaturalTerrain.Generate(profile, 1, 17).Bridges.Single().Axis;
        foreach (int threads in new[] { 2, 4, 0 })
        {
            var replay = NaturalTerrain.Generate(profile, threads, 13);
            Check(first.SequenceEqual(replay.Bridges.Single().Axis), "MG-044 deterministic");
            foreach (var point in first.Skip(1).SkipLast(1))
                Check(replay.Water.IsOcean(point.X, point.Y), "MG-044 ocean corridor");
        }
    }
}
