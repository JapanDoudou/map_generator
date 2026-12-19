using System;
using System.Collections.Generic;
using System.Threading;

namespace MapGenerator.Core;

public sealed record ContinentMap(int Count, Layer<int> Regions);

public static class ContinentGenerator
{
    public static ContinentMap Generate(WorldProfile profile, CancellationToken token = default)
    {
        profile.Validate();
        token.ThrowIfCancellationRequested();
        var grid = profile.Grid;
        var settings = profile.Terrain;
        var range = profile.Continents;
        var stream = new RandomStream(profile.Seed, "continents.v1");
        int count = range.Min + (int)(stream.Next() % (uint)(range.Max - range.Min + 1));
        if (grid.Width < 3 || grid.Height < 3 || (long)count * settings.MinimumArea > (grid.Width - 2) * (grid.Height - 2))
            throw new ArgumentException($"Continents: cannot fit {count} areas of {settings.MinimumArea} tiles inside the ocean border.");

        // Regions, visited cells and a priority queue with geometric capacity growth.
        MemoryBudget.Check(64L * grid.Count, profile.MemoryBudgetBytes);
        var map = new ContinentMap(count, new(grid));
        var visited = new Layer<byte>(grid);
        int id = 0;
        Split(1, 1, grid.Width - 2, grid.Height - 2, count);
        return map;

        void Split(int x, int y, int width, int height, int remaining)
        {
            token.ThrowIfCancellationRequested();
            if (width <= 0 || height <= 0 || width * height / remaining < settings.MinimumArea)
                throw new ArgumentException($"Continents: partition at ({x},{y}) cannot fit {remaining} masses, minimum {settings.MinimumArea}, sea gap {settings.SeaGap}.");
            if (remaining == 1)
            {
                var area = new Block(x, y, x + width, y + height, x, y, x + width, y + height);
                Grow(area, ++id, profile, visited, map.Regions, token);
                return;
            }

            // Split the longer axis and keep the entire intervening strip submerged.
            int first = (remaining + (int)(stream.Next() & 1)) / 2;
            int available = Math.Max(width, height) - settings.SeaGap;
            if (available < 2)
                throw new ArgumentException($"Continents: sea gap {settings.SeaGap} exceeds partition at ({x},{y}).");
            int cut = (int)((long)available * first / remaining);
            if (width >= height)
            {
                Split(x, y, cut, height, first);
                Split(x + cut + settings.SeaGap, y, available - cut, height, remaining - first);
                return;
            }
            Split(x, y, width, cut, first);
            Split(x, y + cut + settings.SeaGap, width, available - cut, remaining - first);
        }
    }

    // Best-first flood, O(A log A) for A land tiles. Linear index breaks priority ties.
    private static void Grow(Block area, int id, WorldProfile profile, Layer<byte> visited, Layer<int> regions, CancellationToken token)
    {
        int width = area.Right - area.Left, height = area.Bottom - area.Top;
        var random = new RandomStream(profile.Seed, "nucleus.v1", (ulong)id);
        int cx = area.Left + width / 2, cy = area.Top + height / 2;
        double tilt = (int)(random.Next() % 101) / 100.0 - 0.5;
        var coast = new FractalNoise(new PerlinNoise(random.Next()).Sample, 5);
        var queue = new PriorityQueue<(int X, int Y), (double Cost, int Index)>();
        int target = Math.Max(profile.Terrain.MinimumArea, (int)(width * height * 0.43));
        Offer(cx, cy);
        for (int i = 0; i < target; i++)
        {
            token.ThrowIfCancellationRequested();
            var (x, y) = queue.Dequeue();
            regions[x, y] = id;
            Offer(x - 1, y);
            Offer(x + 1, y);
            Offer(x, y - 1);
            Offer(x, y + 1);
        }

        void Offer(int x, int y)
        {
            if (x < area.Left || y < area.Top || x >= area.Right || y >= area.Bottom)
                return;
            if (visited[x, y] != 0)
                return;
            visited[x, y] = 1;
            double v = (y - cy) / (double)height;
            double u = (x - cx) / (double)width + tilt * v;
            double roughness = coast.Sample(3.7 * u + 0.25, 4.1 * v + 0.75);
            queue.Enqueue((x, y), (u * u + v * v + profile.Terrain.CoastRoughness * roughness, regions.Grid.Index(x, y)));
        }
    }
}
