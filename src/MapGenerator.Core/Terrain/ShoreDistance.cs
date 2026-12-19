using System;
using System.Threading;

namespace MapGenerator.Core;

internal static class ShoreDistance
{
    // Two chamfer sweeps, O(width * height), distances in tiles on both sides.
    internal static Layer<double> Compute(Layer<int> regions, CancellationToken token)
    {
        var grid = regions.Grid;
        var distance = new Layer<double>(grid);
        Sweep(1);
        Sweep(-1);
        return distance;

        void Sweep(int step)
        {
            int startY = step > 0 ? 0 : grid.Height - 1;
            int startX = step > 0 ? 0 : grid.Width - 1;
            for (int y = startY; (uint)y < grid.Height; y += step)
            {
                token.ThrowIfCancellationRequested();
                for (int x = startX; (uint)x < grid.Width; x += step)
                {
                    if (step > 0)
                        distance[x, y] = double.PositiveInfinity;
                    Visit(x, y, x - step, y, 1);
                    Visit(x, y, x, y - step, 1);
                    Visit(x, y, x - step, y - step, Math.Sqrt(2));
                    Visit(x, y, x + step, y - step, Math.Sqrt(2));
                }
            }
        }

        void Visit(int x, int y, int i, int j, double length)
        {
            if ((uint)i >= grid.Width || (uint)j >= grid.Height)
                return;
            double candidate = regions[x, y] == regions[i, j] ? distance[i, j] + length : length;
            distance[x, y] = Math.Min(distance[x, y], candidate);
        }
    }
}
