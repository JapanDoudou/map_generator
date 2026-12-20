using System.Collections.Generic;
using System.Threading;

namespace MapGenerator.Core;

internal static class DryLand
{
    // One four-neighbor flood fill per dry component, O(grid.Count) overall.
    internal static Layer<int> Largest(ContinentMap land, Layer<byte> footprint, CancellationToken token)
    {
        var grid = land.Regions.Grid;
        var labels = new Layer<int>(grid);
        var largest = new (int Label, int Size)[land.Count + 1];
        var pending = new Queue<RoadPoint>();
        int label = 0;
        for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
            {
                token.ThrowIfCancellationRequested();
                int id = land.Regions[x, y];
                if (id == 0 || labels[x, y] != 0 || footprint[x, y] != 0)
                    continue;
                label++;
                int size = 0;
                Visit(x, y);
                while (pending.TryDequeue(out var point))
                {
                    token.ThrowIfCancellationRequested();
                    size++;
                    Visit(point.X - 1, point.Y);
                    Visit(point.X + 1, point.Y);
                    Visit(point.X, point.Y - 1);
                    Visit(point.X, point.Y + 1);
                }
                if (size > largest[id].Size)
                    largest[id] = (label, size);

                void Visit(int u, int v)
                {
                    if ((uint)u >= grid.Width || (uint)v >= grid.Height)
                        return;
                    if (land.Regions[u, v] != id || labels[u, v] != 0 || footprint[u, v] != 0)
                        return;
                    labels[u, v] = label;
                    pending.Enqueue(new(u, v));
                }
            }

        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
            {
                int id = land.Regions[x, y];
                labels[x, y] = labels[x, y] != 0 && labels[x, y] == largest[id].Label ? id : 0;
            }
        }
        return labels;
    }
}
