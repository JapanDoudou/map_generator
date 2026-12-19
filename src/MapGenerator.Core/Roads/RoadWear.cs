using System;
using System.Collections.Generic;
using System.Linq;

namespace MapGenerator.Core;

public enum WearBasis { Axis, Surface }
public sealed record WearMask(int Total, IReadOnlySet<RoadPoint> Changed);

public static class RoadWear
{
    // At a junction the first line owns the pixel, including its rounding and random stream.
    public static WearMask Apply(RoadGrid grid, IReadOnlyList<RoadLine> lines, int percent,
        ulong seed, WearBasis basis = WearBasis.Axis)
    {
        if ((uint)percent > 100)
            throw new ArgumentOutOfRangeException(nameof(percent));
        if (!Enum.IsDefined(basis))
            throw new ArgumentOutOfRangeException(nameof(basis));
        var owned = new HashSet<RoadPoint>();
        var changed = new HashSet<RoadPoint>();
        for (int id = 0; id < lines.Count; id++)
        {
            var line = lines[id];
            int width = basis == WearBasis.Surface ? line.Width : 1;
            var pixels = new RoadSurface(grid, width).Raster(line.Path);
            int before = owned.Count;
            var eligible = pixels.Where(owned.Add)
                .Where(p => grid.Tile(p.X, p.Y).Terrain != Ground.River)
                .OrderBy(p => p.Y).ThenBy(p => p.X).ToArray();
            int quota = (int)(((owned.Count - before) * (long)percent + 50) / 100);
            if (quota > eligible.Length)
                throw new InvalidOperationException($"Line {id} needs {quota} changes, only {eligible.Length} unprotected pixels.");
            var stream = new RandomStream(seed, "road-wear", (ulong)id);
            for (int i = 0; i < quota; i++)
            {
                int j = i + (int)(stream.Next() % (ulong)(eligible.Length - i));
                changed.Add(eligible[j]);
                eligible[j] = eligible[i];
            }
        }
        return new(owned.Count, changed);
    }
}
