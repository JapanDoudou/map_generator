using System;
using System.Collections.Generic;
using System.Threading;

namespace MapGenerator.Core;

public sealed record CampSite(string Id, TileArea Area, bool Connected)
{
    public RoadPoint Entrance => new(Area.X + Area.Width / 2, Area.Bottom - 1);
    public RoadPoint Approach => new(Entrance.X, Area.Bottom);
}

internal static class CampPlanner
{
    internal static List<CampSite> Reserve(WorldProfile profile, NaturalTerrain terrain, Layer<int> dry, CancellationToken token)
    {
        var camps = new List<CampSite>();
        if (profile.Camps is not { Connected: > 0 } settings)
            return camps;
        const int side = 5;
        if ((long)side * side * settings.Connected > dry.Grid.Count)
            throw Failure();
        var sites = new ExplorationSites(terrain, dry);
        foreach (var area in sites.Reserve(side, new(profile.Seed, "camps.connected.v1"), token))
        {
            camps.Add(new(FormattableString.Invariant($"camp-linked-{camps.Count + 1}"), area, true));
            if (camps.Count == settings.Connected)
                return camps;
        }
        throw Failure();

        ArgumentException Failure() => new($"Camps · {camps.Count}/{settings.Connected} sites desservis sur sol sec.");
    }

    internal static IReadOnlyList<CampSite> Complete(WorldProfile profile, NaturalTerrain terrain, Layer<int> dry,
        List<CampSite> camps, IEnumerable<RoadPoint> roads, CancellationToken token)
    {
        if (profile.Camps is not { Isolated: > 0 } settings)
            return camps.AsReadOnly();
        var mask = new Layer<byte>(dry.Grid);
        foreach (var p in roads)
        {
            token.ThrowIfCancellationRequested();
            mask[p.X, p.Y] = 1;
        }
        foreach (var bridge in terrain.Bridges)
            foreach (var p in bridge.Axis)
            {
                token.ThrowIfCancellationRequested();
                mask[p.X, p.Y] = 1;
            }
        var distances = new ObstacleIndex(mask, token);
        var sites = new ExplorationSites(terrain, dry);
        int count = 0;
        foreach (var area in sites.Reserve(3, new(profile.Seed, "camps.isolated.v1"), token, Remote))
        {
            count++;
            camps.Add(new(FormattableString.Invariant($"camp-isolated-{count}"), area, false));
            if (count == settings.Isolated)
                break;
        }
        return camps.AsReadOnly();

        bool Remote(TileArea area)
        {
            for (int y = area.Y; y < area.Bottom; y++)
                for (int x = area.X; x < area.Right; x++)
                    if (distances.Distance(x, y) < settings.MinimumRoadDistanceTiles)
                        return false;
            return true;
        }
    }
}
