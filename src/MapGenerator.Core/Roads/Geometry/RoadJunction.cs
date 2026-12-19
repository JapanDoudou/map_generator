using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace MapGenerator.Core;

public enum RoadKind { Main, Secondary, Track, Trail }
public sealed record RoadLine(RoadKind Kind, int Width, RoadPath Path);

public static class RoadJunction
{
    public static RoadLine? Attach(RoadGrid grid, RoadAccess[] starts, IEnumerable<RoadLine> network,
        RoadKind kind, NetworkOptions options, CancellationToken token = default)
    {
        // Every dry point is a possible endpoint. Positive costs exclude any redundant shared suffix.
        var targets = network.SelectMany(line => line.Path.Axis).Distinct()
            .Select(p => new RoadAccess(new(p.X, p.Y, Heading.North, options.Width), 0)).ToArray();
        var route = GateRouter.Connect(grid, starts, targets, options.Turn, token, options.Width, options.Crossings);
        return route == null ? null : new(kind, options.Width, route.Path);
    }
}
