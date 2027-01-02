using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;

namespace MapGenerator.Core;

// The caller owns the dry land mask. Positive labels identify dry continents, zero excludes water and isolated patches.
internal sealed class ExplorationSites(NaturalTerrain terrain, Layer<int> dry)
{
    internal const int Reserved = -1;

    // An odd stride visits every slot of the enclosing power of two exactly once.
    // Fewer than 2N candidates, no shuffle buffer, O(N * side²) in the worst case.
    internal IEnumerable<TileArea> Reserve(int side, RandomStream random, CancellationToken token,
        Func<TileArea, bool>? eligible = null, bool southAccess = false)
    {
        var grid = dry.Grid;
        uint length = BitOperations.RoundUpToPowerOf2((uint)grid.Count);
        uint mask = length - 1;
        uint index = (uint)(random.Next() & mask);
        uint stride = (uint)(random.Next() & mask) | 1;
        for (uint i = 0; i < length; i++, index = (index + stride) & mask)
        {
            token.ThrowIfCancellationRequested();
            if (index >= grid.Count)
                continue;
            int x = (int)index % grid.Width, y = (int)index / grid.Width;
            var area = new TileArea(x, y, side, side);
            if (dry[x, y] > 0 && ReserveAt(area, eligible, southAccess) == null)
                yield return area;
        }
    }

    internal string? ReserveAt(TileArea area, Func<TileArea, bool>? eligible, bool southAccess)
    {
        if (!area.Fits(dry.Grid))
            return "emprise hors grille";
        var ring = new TileArea(area.X - 1, area.Y - 1, area.Width + 2, area.Height + 2);
        var conflict = Conflict(ring);
        if (conflict != null)
            return conflict;
        // The extra row keeps the approach off adjacent gates and away from the water's edge.
        if (southAccess)
        {
            conflict = Conflict(new(area.X + area.Width / 2 - 1, area.Bottom + 1, 3, 1));
            if (conflict != null)
                return conflict;
        }
        if (eligible?.Invoke(area) == false)
            return "distance aux localités insuffisante";
        for (int row = area.Y; row < area.Bottom; row++)
            for (int column = area.X; column < area.Right; column++)
                dry[column, row] = Reserved;
        return null;
    }

    private string? Conflict(TileArea ring)
    {
        if (!ring.Fits(dry.Grid))
            return "couronne hors grille";
        // The ocean is already excluded from dry. Protect both landings even on a free border.
        foreach (var bridge in terrain.Bridges)
            if (Contains(bridge.Axis[0]) || Contains(bridge.Axis[^1]))
                return "chevauchement avec un pont";
        for (int y = ring.Y; y < ring.Bottom; y++)
            for (int x = ring.X; x < ring.Right; x++)
            {
                if (terrain.Frontiers.Reserved(x, y))
                    return "chevauchement avec un franchissement";
                if (dry[x, y] == Reserved)
                    return "chevauchement avec une réservation";
                if (dry[x, y] == 0 || terrain.Water.IsLake(x, y))
                    return "hors de la composante sèche";
            }
        return null;

        bool Contains(RoadPoint point) => point.X >= ring.X && point.X < ring.Right &&
            point.Y >= ring.Y && point.Y < ring.Bottom;
    }
}
