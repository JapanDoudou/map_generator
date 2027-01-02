using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;

namespace MapGenerator.Core;

// The caller owns the dry land mask. Zero already excludes settlements and water.
internal sealed class ExplorationSites(NaturalTerrain terrain, Layer<int> dry)
{
    // An odd stride visits every slot of the enclosing power of two exactly once.
    // Fewer than 2N candidates, no shuffle buffer, O(N * side²) in the worst case.
    internal IEnumerable<TileArea> Reserve(int side, RandomStream random, CancellationToken token,
        Func<TileArea, bool>? eligible = null)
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
            if (dry[x, y] == 0 || !Clear(new(x - 1, y - 1, side + 2, side + 2)))
                continue;
            var area = new TileArea(x, y, side, side);
            if (eligible?.Invoke(area) == false)
                continue;
            for (int row = y; row < y + side; row++)
                for (int column = x; column < x + side; column++)
                    dry[column, row] = 0;
            yield return area;
        }
    }

    private bool Clear(TileArea ring)
    {
        if (!ring.Fits(dry.Grid))
            return false;
        // The ocean is already excluded from dry. Protect both landings even on a free border.
        foreach (var bridge in terrain.Bridges)
            if (Contains(bridge.Axis[0]) || Contains(bridge.Axis[^1]))
                return false;
        for (int y = ring.Y; y < ring.Bottom; y++)
            for (int x = ring.X; x < ring.Right; x++)
                if (dry[x, y] == 0 || terrain.Water.IsLake(x, y) || terrain.Frontiers.Reserved(x, y))
                    return false;
        return true;

        bool Contains(RoadPoint point) => point.X >= ring.X && point.X < ring.Right &&
            point.Y >= ring.Y && point.Y < ring.Bottom;
    }
}
