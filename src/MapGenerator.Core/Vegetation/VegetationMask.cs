using System.Threading;

namespace MapGenerator.Core;

internal static class VegetationMask
{
    internal static Layer<byte> Build(NaturalTerrain terrain, NaturalNetwork network, CancellationToken token)
    {
        var grid = terrain.Biomes.Types.Grid;
        var blocked = new Layer<byte>(grid);
        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
                if (terrain.Biomes.Types[x, y] == 0 || terrain.Rivers.Footprint[x, y] != 0)
                    blocked[x, y] = 1;
        }
        foreach (var edge in terrain.Frontiers.Crossings)
        {
            token.ThrowIfCancellationRequested();
            blocked[edge.A.X, edge.A.Y] = 1;
            blocked[edge.B.X, edge.B.Y] = 1;
        }
        foreach (var site in network.Sites)
            for (int y = site.Area.Y; y < site.Area.Bottom; y++)
            {
                token.ThrowIfCancellationRequested();
                for (int x = site.Area.X; x < site.Area.Right; x++)
                    blocked[x, y] = 1;
            }
        foreach (var dungeon in network.Dungeons)
            Reserve(dungeon.Area, dungeon.Approach);
        foreach (var camp in network.Camps)
            Reserve(camp.Area, camp.Approach);
        foreach (var site in network.Landmarks)
        {
            Reserve(site.Area, site.Approach);
            blocked[site.Approach.X, site.Approach.Y + 1] = 1;
        }

        void Reserve(TileArea area, RoadPoint approach)
        {
            token.ThrowIfCancellationRequested();
            for (int y = area.Y; y < area.Bottom; y++)
                for (int x = area.X; x < area.Right; x++)
                    blocked[x, y] = 1;
            blocked[approach.X, approach.Y] = 1;
        }
        foreach (var point in network.Cells.Keys)
        {
            token.ThrowIfCancellationRequested();
            blocked[point.X, point.Y] = 1;
        }
        foreach (var point in network.Gates)
            blocked[point.X, point.Y] = 1;
        foreach (var bridge in terrain.Bridges)
            foreach (var point in bridge.Axis)
            {
                token.ThrowIfCancellationRequested();
                blocked[point.X, point.Y] = 1;
            }
        return blocked;
    }

    internal static bool TryPlace(WorldEntity entity, EntityStore store, Layer<byte> blocked)
    {
        var area = entity.Area;
        if (!Clear(area, blocked))
            return false;
        store.Add(entity);
        for (int row = area.Y; row < area.Bottom; row++)
            for (int column = area.X; column < area.Right; column++)
                blocked[column, row] = 1;
        return true;
    }

    private static bool Clear(TileArea area, Layer<byte> blocked)
    {
        if (!area.Fits(blocked.Grid))
            return false;
        for (int y = area.Y; y < area.Bottom; y++)
            for (int x = area.X; x < area.Right; x++)
                if (blocked[x, y] != 0)
                    return false;
        return true;
    }
}
