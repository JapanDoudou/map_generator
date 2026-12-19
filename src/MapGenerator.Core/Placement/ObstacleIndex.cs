using System;
using System.Threading;

namespace MapGenerator.Core;

public readonly record struct TileArea(int X, int Y, int Width, int Height)
{
    public int Right => checked(X + Width);
    public int Bottom => checked(Y + Height);
    public bool Fits(Grid grid)
    {
        if (Width <= 0 || Height <= 0 || X < 0 || Y < 0)
            return false;
        return X <= grid.Width - Width && Y <= grid.Height - Height;
    }
}

// Snapshot of a nonzero obstacle mask. Two linear sweeps, constant-time queries.
public sealed class ObstacleIndex
{
    private readonly Layer<int> prefix;
    private readonly Layer<int> distance;
    public Grid Grid => prefix.Grid;

    public ObstacleIndex(Layer<byte> mask, CancellationToken token = default)
    {
        prefix = new(mask.Grid);
        distance = new(mask.Grid);
        for (int y = 0; y < Grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            int row = 0;
            for (int x = 0; x < Grid.Width; x++)
            {
                bool blocked = mask[x, y] != 0;
                if (blocked)
                    row++;
                prefix[x, y] = row + Sum(x, y - 1);
                int d = blocked ? 0 : int.MaxValue;
                if (x > 0)
                    d = Math.Min(d, Next(distance[x - 1, y]));
                if (y > 0)
                    d = Math.Min(d, Next(distance[x, y - 1]));
                distance[x, y] = d;
            }
        }
        for (int y = Grid.Height - 1; y >= 0; y--)
        {
            token.ThrowIfCancellationRequested();
            for (int x = Grid.Width - 1; x >= 0; x--)
            {
                int d = distance[x, y];
                if (x + 1 < Grid.Width)
                    d = Math.Min(d, Next(distance[x + 1, y]));
                if (y + 1 < Grid.Height)
                    d = Math.Min(d, Next(distance[x, y + 1]));
                distance[x, y] = d;
            }
        }
    }

    private static int Next(int d) => d == int.MaxValue ? d : d + 1;
    private int Sum(int x, int y) => x < 0 || y < 0 ? 0 : prefix[x, y];
    public int Distance(int x, int y) => distance[x, y];

    public int Count(TileArea area)
    {
        if (!area.Fits(Grid))
            throw new ArgumentOutOfRangeException(nameof(area));
        int left = area.X - 1, top = area.Y - 1, right = area.Right - 1, bottom = area.Bottom - 1;
        return Sum(right, bottom) - Sum(left, bottom) - Sum(right, top) + Sum(left, top);
    }
}
