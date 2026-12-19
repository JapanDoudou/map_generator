using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;

namespace MapGenerator.Core;

public sealed record SampleNetwork(SampleMap Map, NetworkPlan Plan, IReadOnlyList<RoadLine> Lines,
    IReadOnlyDictionary<RoadPoint, RoadKind> Cells, WearMask Wear, IReadOnlySet<RoadPoint> Gates)
{
    public const int Percent = 20;
    public string GraphJson => JsonSerializer.Serialize(new
    {
        Plan.Candidates,
        Selected = Plan.Forest.Links.Select(p => new { p.A, p.B }),
        Lines,
        Gates = Gates.OrderBy(p => p.Y).ThenBy(p => p.X),
        Surface = Cells.Keys.OrderBy(p => p.Y).ThenBy(p => p.X),
        Wear.Total,
        Changed = Wear.Changed.OrderBy(p => p.Y).ThenBy(p => p.X)
    });

    public static SampleNetwork Build(SampleMap map, CancellationToken token = default)
    {
        return Build(map, PlacementStudy.Build(map, token: token), token);
    }

    public static SampleNetwork Build(SampleMap map, PlacementStudy study, CancellationToken token = default)
    {
        var cities = study.Sites.Where(s => s.Kind == SettlementKind.City).ToArray();
        var villages = study.Sites.Where(s => s.Kind == SettlementKind.Village).ToArray();
        if (cities.Length < 2 || villages.Length != 1)
            throw new ArgumentException("The road prototype needs at least two cities and one village.", nameof(study));
        TownEntrance[] Approaches(Settlement site, int width) => site.Gates
            .Where(g => g.Width >= width).Select(g => TownEntrance.From(site, g, width)).ToArray();
        return Route(new SampleMap(map, study),
            cities.Select(s => Approaches(s, SampleRoad.Options.Width)).ToArray(),
            Approaches(villages[0], 1), cities.SelectMany(s => Approaches(s, 1)).ToArray(), token);
    }

    public static SampleNetwork BuildReference(SampleMap map, CancellationToken token = default)
    {
        int width = SampleRoad.Options.Width;
        return Route(map, [
            [SampleRoad.ReferenceEntrance(0,Heading.East,width),SampleRoad.ReferenceEntrance(0,Heading.South,width)],
            [SampleRoad.ReferenceEntrance(1,Heading.West,width)],
            [SampleRoad.ReferenceEntrance(2,Heading.North,width)]],
            [SampleRoad.ReferenceEntrance(3, Heading.North, 1)], [SampleRoad.ReferenceEntrance(1, Heading.South, 1)], token);
    }

    private static SampleNetwork Route(SampleMap map, TownEntrance[][] cityGates,
        TownEntrance[] villageGates, TownEntrance[] destinations, CancellationToken token)
    {
        var grid = SampleRoad.Terrain(map, token);
        var options = SampleRoad.Options with { PreferFacing = true };
        var cities = cityGates.Select(group => group.Select(e => e.Access).ToArray()).ToArray();
        var curves = new RoadCurves(grid, options.Width, 12);
        var candidates = PairSearch.Evaluate(grid, cities, options, token).Select(pair =>
            pair.Route is { } route ? pair with { Route = route with { Path = curves.Fit(route) } } : pair).ToArray();
        var plan = new NetworkPlan(new int[cities.Length], candidates, Kruskal.Select(cities.Length, candidates));
        if (plan.Forest.Groups.Count != 1)
            throw new InvalidOperationException("Disconnected sample cities.");
        var lines = plan.Forest.Links.Select(p => new RoadLine(RoadKind.Main, options.Width, p.Route!.Path)).ToList();

        var used = cityGates.SelectMany(group => group).Where(entry => plan.Forest.Links.Any(
            p => p.Route!.From == entry.Access || p.Route.To == entry.Access)).ToArray();
        bool Available(TownEntrance entry) => !used.Any(u => u.Threshold.X == entry.Threshold.X &&
            u.Threshold.Y == entry.Threshold.Y);
        var starts = villageGates.Select(e => e.Access).ToArray();
        GateRoute? Connect(IEnumerable<TownEntrance> ends) => GateRouter.Connect(grid, starts,
            ends.Select(e => e.Access).ToArray(), token: token, crossings: options.Crossings);
        var track = Connect(destinations.Where(Available)) ?? Connect(destinations)
            ?? throw new InvalidOperationException("Disconnected sample village.");
        lines.Add(new(RoadKind.Track, 1, new RoadCurves(grid, 1, 8).Fit(track)));

        var cells = new Dictionary<RoadPoint, RoadKind>();
        foreach (var line in lines)
        {
            token.ThrowIfCancellationRequested();
            foreach (var p in new RoadSurface(grid, line.Width).Raster(line.Path))
                cells.TryAdd(p, line.Kind);
        }
        var wear = RoadWear.Apply(grid, lines, Percent, 42, WearBasis.Surface);
        var gates = new HashSet<RoadPoint>();
        foreach (var entry in used)
            entry.Connect(cells, gates, RoadKind.Main);
        villageGates.Single(e => e.Access == track.From).Connect(cells, gates, RoadKind.Track);
        destinations.Single(e => e.Access == track.To).Connect(cells, gates, RoadKind.Track);
        return new(map, plan, lines, cells, wear, gates);
    }
}
