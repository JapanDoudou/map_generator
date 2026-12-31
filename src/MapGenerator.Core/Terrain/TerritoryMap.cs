using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;

namespace MapGenerator.Core;

public sealed record Territory(int Id, byte Biome, int Difficulty, IReadOnlyList<int> Neighbors);

public sealed class TerritoryMap
{
    private readonly Layer<int> ids;

    private TerritoryMap(Layer<int> ids, Dictionary<int, Territory> items)
    {
        this.ids = ids;
        Items = new ReadOnlyDictionary<int, Territory>(items);
    }

    public IReadOnlyDictionary<int, Territory> Items { get; }

    internal Grid Grid => ids.Grid;
    internal int IdAt(int x, int y) => ids[x, y];

    public Territory? this[int x, int y] => Items.GetValueOrDefault(ids[x, y]);

    // One flood per component. O(tiles + edges log degree) with a single queue and a four-byte id per tile.
    public static TerritoryMap Compute(Layer<byte> types, Layer<short> heights, TerrainSettings settings,
        CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        settings.Validate();
        var grid = types.Grid;
        if (grid != heights.Grid)
            throw new ArgumentException("Territories: incompatible layer dimensions.", nameof(heights));
        var ids = new Layer<int>(grid);
        var items = new Dictionary<int, Territory>();
        var edges = new Dictionary<int, List<int>>();
        var queue = new Queue<int>();
        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
            {
                byte biome = types[x, y];
                if (biome == 0 || ids[x, y] != 0)
                    continue;
                if (biome > BiomeGenerator.TypeCount)
                    throw new ArgumentException($"Territories: unknown biome {biome} at ({x},{y}).", nameof(types));
                Flood(grid.Index(x, y) + 1, biome);
            }
        }
        return new(ids, items);

        void Flood(int id, byte biome)
        {
            var previous = new HashSet<int>();
            int area = 0;
            long rise = 0;
            int first = id - 1;
            ids[first % grid.Width, first / grid.Width] = id;
            queue.Enqueue(first);
            while (queue.TryDequeue(out int index))
            {
                token.ThrowIfCancellationRequested();
                int x = index % grid.Width, y = index / grid.Width;
                area++;
                rise += heights[x, y] - settings.SeaLevelMeters;
                Visit(x - 1, y);
                Visit(x + 1, y);
                Visit(x, y - 1);
                Visit(x, y + 1);
            }
            // New ids increase, so reverse links always append in order.
            var neighbors = new List<int>(previous);
            neighbors.Sort();
            foreach (int neighbor in neighbors)
            {
                token.ThrowIfCancellationRequested();
                edges[neighbor].Add(id);
            }
            edges.Add(id, neighbors);
            items.Add(id, new(id, biome, Difficulty(rise, area, settings), neighbors.AsReadOnly()));

            void Visit(int x, int y)
            {
                if ((uint)x >= grid.Width || (uint)y >= grid.Height)
                    return;
                int owner = ids[x, y];
                if (owner != 0)
                {
                    if (owner != id)
                        previous.Add(owner);
                    return;
                }
                if (types[x, y] != biome)
                    return;
                ids[x, y] = id;
                queue.Enqueue(grid.Index(x, y));
            }
        }
    }

    private static int Difficulty(long rise, int area, TerrainSettings settings)
    {
        long range = (long)area * (settings.MaximumMeters - settings.SeaLevelMeters);
        if (rise * 100 >= 30 * range)
            return 3;
        return rise * 100 >= 15 * range ? 2 : 1;
    }
}
