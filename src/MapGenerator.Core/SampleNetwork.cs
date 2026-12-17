using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;

namespace MapGenerator.Core;

public sealed record SampleNetwork(NetworkPlan Plan, IReadOnlyList<RoadLine> Lines,
    IReadOnlyDictionary<RoadPoint,RoadKind> Cells, WearMask Wear, IReadOnlySet<RoadPoint> Gates)
{
    public const int Percent = 20;
    public string GraphJson => JsonSerializer.Serialize(new
    {
        Plan.Candidates,
        Selected = Plan.Forest.Links.Select(p=>new { p.A,p.B }),
        Lines, Gates = Gates.OrderBy(p=>p.Y).ThenBy(p=>p.X),
        Surface = Cells.Keys.OrderBy(p=>p.Y).ThenBy(p=>p.X),
        Wear.Total, Changed = Wear.Changed.OrderBy(p=>p.Y).ThenBy(p=>p.X)
    });

    public static SampleNetwork Build(SampleMap map, CancellationToken token = default)
    {
        var grid = SampleRoad.Terrain(map,token);
        var options = SampleRoad.Options with { PreferFacing=true };
        var entrances = new[]
        {
            TownEntrance.Create(0,Heading.East,options.Width),
            TownEntrance.Create(0,Heading.South,options.Width),
            TownEntrance.Create(1,Heading.West,options.Width),
            TownEntrance.Create(2,Heading.North,options.Width)
        };
        RoadAccess[][] cities = [[entrances[0].Access,entrances[1].Access],
            [entrances[2].Access],[entrances[3].Access]];
        var curves = new RoadCurves(grid,options.Width,12);
        var candidates = PairSearch.Evaluate(grid,cities,options,token).Select(pair=>
            pair.Route is { } route ? pair with { Route=route with { Path=curves.Fit(route) } } : pair).ToArray();
        var plan = new NetworkPlan(new int[cities.Length],candidates,Kruskal.Select(cities.Length,candidates));
        if (plan.Forest.Groups.Count!=1) throw new InvalidOperationException("Disconnected sample cities.");
        var lines = plan.Forest.Links.Select(p=>new RoadLine(RoadKind.Main,options.Width,p.Route!.Path)).ToList();

        var village = TownEntrance.Create(3,Heading.North,1);
        var south = TownEntrance.Create(1,Heading.South,1);
        var track = GateRouter.Connect(grid,[village.Access],[south.Access],token:token)
            ?? throw new InvalidOperationException("Disconnected sample village.");
        lines.Add(new(RoadKind.Track,1,new RoadCurves(grid,1,8).Fit(track)));

        var cells = new Dictionary<RoadPoint,RoadKind>();
        foreach (var line in lines)
        {
            token.ThrowIfCancellationRequested();
            foreach (var p in new RoadSurface(grid,line.Width).Raster(line.Path))
                cells.TryAdd(p,line.Kind);
        }
        var wear = RoadWear.Apply(grid,lines,Percent,42,WearBasis.Surface);
        var gates = new HashSet<RoadPoint>();
        foreach (var entry in entrances)
            if (plan.Forest.Links.Any(p=>p.Route!.From==entry.Access || p.Route.To==entry.Access))
                entry.Connect(cells,gates,RoadKind.Main);
        village.Connect(cells,gates,RoadKind.Track);
        south.Connect(cells,gates,RoadKind.Track);
        return new(plan,lines,cells,wear,gates);
    }
}
