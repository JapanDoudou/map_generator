using System;
using System.Collections.Generic;
using System.Threading;

namespace MapGenerator.Core;

internal sealed class ContinentalGrowth
{
    private readonly Grid grid;
    private readonly TerrainSettings settings;
    private readonly CancellationToken token;
    private readonly RandomStream random;
    private readonly FractalNoise field;
    private readonly Layer<int> visited;
    private readonly Layer<int> reserved;
    private readonly double scale;
    internal Layer<int> Regions { get; }

    internal ContinentalGrowth(WorldProfile profile, ulong attempt, CancellationToken token)
    {
        grid = profile.Grid;
        settings = profile.Terrain;
        this.token = token;
        random = new(profile.Seed, "nuclei.v2", attempt);
        field = new(new PerlinNoise(new RandomStream(profile.Seed, "continents.field.v2", attempt).Next()).Sample, 6);
        scale = 7.0 / Math.Min(grid.Width, grid.Height);
        Regions = new(grid);
        visited = new(grid);
        reserved = new(grid);
    }

    // Best-first flood, O(A log A + A * gap) for A land tiles.
    internal bool Grow(int id, int target, bool reserveStraits)
    {
        token.ThrowIfCancellationRequested();
        double radius = Math.Sqrt(target / Math.PI);
        var (cx, cy) = Nucleus(radius);
        if (cx == 0)
            return false;
        double tilt = (int)(random.Next() % 151) / 100.0 - 0.75;
        var queue = new PriorityQueue<(int X, int Y), (double Cost, int Index)>();
        Offer(cx, cy);
        for (int i = 0; i < target; i++)
        {
            token.ThrowIfCancellationRequested();
            if (!queue.TryDequeue(out var point, out _))
                return i >= settings.MinimumArea;
            var (x, y) = point;
            Regions[x, y] = id;
            if (reserveStraits)
                Reserve(x, y, id);
            Offer(x - 1, y);
            Offer(x + 1, y);
            Offer(x, y - 1);
            Offer(x, y + 1);
        }
        return true;

        void Offer(int x, int y)
        {
            int edge = Edge(x, y);
            if (edge == 0 || visited[x, y] == id || (reserved[x, y] != 0 && reserved[x, y] != id))
                return;
            visited[x, y] = id;
            double v = (y - cy) / radius;
            double u = (x - cx) / radius + tilt * v;
            double coast = field.Sample(scale * x, scale * y) + 0.35 * field.Sample(3 * scale * x, 3 * scale * y);
            double margin = radius / (edge + 0.05 * radius);
            double cost = u * u + v * v + 15 * settings.CoastRoughness * coast + 0.12 * margin * margin;
            queue.Enqueue((x, y), (cost, grid.Index(x, y)));
        }
    }

    private (int X, int Y) Nucleus(double radius)
    {
        double best = double.NegativeInfinity;
        (int, int) point = default;
        for (int i = 0; i < 64; i++)
        {
            int x = 1 + (int)(random.Next() % (uint)(grid.Width - 2));
            int y = 1 + (int)(random.Next() % (uint)(grid.Height - 2));
            if (reserved[x, y] != 0)
                continue;
            double score = Math.Min(1, Edge(x, y) / radius) - field.Sample(scale * x, scale * y);
            int step = Math.Max(1, (int)(radius * 0.7));
            for (int j = y - step; j <= y + step; j += step)
                for (int k = x - step; k <= x + step; k += step)
                    if (Edge(k, j) <= 0 || reserved[k, j] != 0)
                        score -= 0.15;
            if (score > best)
            {
                best = score;
                point = (x, y);
            }
        }
        return point;
    }

    private int Edge(int x, int y) => Math.Min(Math.Min(x, grid.Width - 1 - x), Math.Min(y, grid.Height - 1 - y));

    private void Reserve(int x, int y, int id)
    {
        int gap = Math.Min(settings.SeaGap, Math.Max(grid.Width, grid.Height));
        int left = Math.Max(1, x - gap), right = Math.Min(grid.Width - 2, x + gap);
        int top = Math.Max(1, y - gap), bottom = Math.Min(grid.Height - 2, y + gap);
        // An adjacent land tile has already reserved all but one strip of this square.
        if (Regions[x - 1, y] == id)
            left = right;
        else if (Regions[x + 1, y] == id)
            right = left;
        else if (Regions[x, y - 1] == id)
            top = bottom;
        else if (Regions[x, y + 1] == id)
            bottom = top;
        for (int j = top; j <= bottom; j++)
        {
            token.ThrowIfCancellationRequested();
            for (int i = left; i <= right; i++)
                if (reserved[i, j] == 0)
                    reserved[i, j] = id;
        }
    }
}
