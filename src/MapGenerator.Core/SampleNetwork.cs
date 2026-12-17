using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;

namespace MapGenerator.Core;

public sealed record SampleNetwork(NetworkPlan Plan, IReadOnlyList<RoadLine> Lines,
    IReadOnlyDictionary<RoadPoint,RoadKind> Cells, WearMask Wear)
{
    public const int Percent = 20;
    public string GraphJson => JsonSerializer.Serialize(new
    {
        Plan.Candidates,
        Selected = Plan.Forest.Links.Select(p=>new { p.A,p.B }),
        Lines, Wear.Total, Changed = Wear.Changed.OrderBy(p=>p.Y).ThenBy(p=>p.X)
    });

    public static SampleNetwork Build(SampleMap map, CancellationToken token = default)
    {
        var grid = SampleRoad.Terrain(map,token);
        var options = SampleRoad.Options;
        RoadAccess[][] cities = [[SampleRoad.West],[SampleRoad.East],[new(new(135,333,Heading.North,3),22)]];
        var plan = NetworkRecovery.Find(_=>grid,cities,[],options,token:token);
        if (plan.Forest.Groups.Count!=1) throw new InvalidOperationException("Disconnected sample cities.");
        var lines = plan.Forest.Links.Select(p=>new RoadLine(RoadKind.Main,options.Width,p.Route!.Path)).ToList();
        RoadAccess village = new(new(404,322,Heading.North,1),11);
        lines.Add(RoadJunction.Attach(grid,[village],lines,RoadKind.Track,options with { Width=1 },token)
            ?? throw new InvalidOperationException("Disconnected sample village."));

        var cells = new Dictionary<RoadPoint,RoadKind>();
        foreach (var line in lines)
        {
            token.ThrowIfCancellationRequested();
            foreach (var p in new RoadSurface(grid,line.Width).Raster(line.Path))
                cells.TryAdd(p,line.Kind);
        }
        var wear = RoadWear.Apply(grid,lines,Percent,42,WearBasis.Surface);
        return new(plan,lines,cells,wear);
    }
}
