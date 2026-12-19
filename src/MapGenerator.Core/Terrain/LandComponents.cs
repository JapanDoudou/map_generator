using System;
using System.Threading;

namespace MapGenerator.Core;

public readonly record struct LandCount(int Continents, int Islets);

public static class LandComponents
{
    // Four-neighbor flood fill. Each tile enters the work queue at most once, O(N).
    public static LandCount Count(Layer<short> elevation, TerrainSettings settings, CancellationToken token = default)
    {
        settings.Validate();
        token.ThrowIfCancellationRequested();
        var grid = elevation.Grid;
        var seen = new bool[grid.Count];
        var queue = new int[grid.Count];
        int continents = 0, islets = 0;
        int tail;
        for (int start = 0; start < grid.Count; start++)
        {
            token.ThrowIfCancellationRequested();
            tail = 0;
            Visit(start);
            if (tail == 0)
                continue;
            for (int head = 0; head < tail; head++)
            {
                token.ThrowIfCancellationRequested();
                int index = queue[head];
                int x = index % grid.Width;
                if (x > 0)
                    Visit(index - 1);
                if (x < grid.Width - 1)
                    Visit(index + 1);
                if (index >= grid.Width)
                    Visit(index - grid.Width);
                if (index < grid.Count - grid.Width)
                    Visit(index + grid.Width);
            }
            if (tail < settings.MinimumArea)
                islets++;
            else
                continents++;
        }
        return new(continents, islets);

        void Visit(int index)
        {
            if (seen[index])
                return;
            seen[index] = true;
            if (elevation[index % grid.Width, index / grid.Width] > settings.SeaLevelMeters)
                queue[tail++] = index;
        }
    }

    // The pre-relief partition owns the straits. Only threshold violations are changed.
    public static Heightmap Repair(Heightmap source, TerrainSettings settings, CancellationToken token = default)
    {
        var grid = source.Elevation.Grid;
        var land = source.Land;
        if (grid != land.Regions.Grid || land.Count < 1 || land.Count > grid.Count)
            throw new ArgumentException("Continents: invalid reference grid or target.", nameof(source));
        var actual = Count(source.Elevation, settings, token);
        var expected = new LandCount(land.Count, 0);
        short sea = settings.SeaLevelMeters;
        Layer<short>? copy = null;
        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
            {
                int id = land.Regions[x, y];
                if (id < 0 || id > land.Count)
                    throw new ArgumentException($"Continents: invalid region {id} at ({x},{y}).", nameof(source));
                if ((source.Elevation[x, y] > sea) == (id != 0))
                    continue;
                copy ??= Copy(source.Elevation, token);
                copy[x, y] = id == 0 ? sea : (short)(sea + 1);
            }
        }
        if (copy != null)
            actual = Count(copy, settings, token);
        if (actual != expected)
            throw new ArgumentException($"Continents: expected {expected}, found {actual} after repair.", nameof(source));
        return copy == null ? source : source with { Elevation = copy };
    }

    private static Layer<short> Copy(Layer<short> source, CancellationToken token)
    {
        var copy = new Layer<short>(source.Grid);
        for (int y = 0; y < source.Grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < source.Grid.Width; x++)
                copy[x, y] = source[x, y];
        }
        return copy;
    }
}
