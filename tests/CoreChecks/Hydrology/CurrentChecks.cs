using MapGenerator.Core;
using static Assertions;

internal static class CurrentChecks
{
    internal static void Run()
    {
        var grid = new Grid(3, 2, metersPerTile: 10);
        var rivers = new RiverMap(new(grid), new(grid), new(grid));
        var next = new Layer<int>(grid);
        var surface = new Layer<short>(grid);
        rivers.Width[0, 0] = rivers.Width[0, 1] = rivers.Width[1, 0] = 1;
        rivers.Bed[0, 0] = rivers.Bed[0, 1] = 12;
        rivers.Bed[1, 0] = 2;
        rivers.Bed[2, 0] = -100;
        next[0, 0] = next[0, 1] = 1;
        next[1, 0] = 2;
        next[2, 0] = -1;
        var settings = new HydrologySettings(GradeDistanceTiles: 1, RapidsPercent: 20, WaterfallPercent: 80);
        var currents = RiverCurrents.Compute(rivers, next, surface, settings);
        Check(currents.Kind[0, 0] == RiverCurrents.Waterfall && currents.GradePercent[0, 0] == 100, "MG-040 straight");
        Check(currents.Kind[0, 1] == RiverCurrents.Rapids && Math.Abs(currents.GradePercent[0, 1] - 70.710678) < 0.001, "MG-040 diagonal");
        Check(currents.Kind[1, 0] == RiverCurrents.Calm && currents.GradePercent[1, 0] == 20, "MG-040 sea surface and equality");
        Check(currents.Kind[2, 0] == 0 && currents.Kind[1, 1] == 0 && next[0, 1] == 1, "MG-040 direction and dry cells");
        var longer = RiverCurrents.Compute(rivers, next, surface, settings with { GradeDistanceTiles = 3, WaterfallPercent = 60 });
        Check(longer.GradePercent[0, 0] == 60 && longer.Kind[0, 0] == RiverCurrents.Rapids, "MG-040 short reach and equality");
        Check(Math.Abs(longer.GradePercent[0, 1] - 49.705627) < 0.001, "MG-040 bend");
        Reject<OperationCanceledException>(() => RiverCurrents.Compute(rivers, next, surface, settings, new(true)), "MG-040 cancel");
        Reject<ArgumentException>(() => RiverCurrents.Compute(rivers, next, new(new Grid(1, 1)), settings), "MG-040 grid");
        next[0, 0] = 2;
        Reject<ArgumentException>(() => RiverCurrents.Compute(rivers, next, surface, settings), "MG-040 skipped cell");
        var profile = new WorldProfile { Hydrology = settings };
        Check(ProfileJson.Read(ProfileJson.Write(profile)).Hydrology == settings, "MG-040 profile");
        foreach (var invalid in new[] { settings with { GradeDistanceTiles = 0 }, settings with { GradeDistanceTiles = 65 },
            settings with { RapidsPercent = -1 }, settings with { WaterfallPercent = 20 } })
            Reject<ArgumentException>(() => new WorldProfile { Hydrology = invalid }.Validate(), "MG-040 settings");
    }
}
