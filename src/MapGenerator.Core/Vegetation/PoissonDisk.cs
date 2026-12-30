using System;
using System.Threading;

namespace MapGenerator.Core;

public static class PoissonDisk
{
    private readonly record struct Candidate(int X, int Y, ulong Priority);

    // One byte per tile. A one denotes an anchor, including pairs exactly at the minimum distance.
    public static Layer<byte> Sample(Grid grid, ulong seed, int minimumDistanceTiles,
        int threads = 0, int blockSize = 64, CancellationToken token = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(minimumDistanceTiles);
        ArgumentOutOfRangeException.ThrowIfNegative(threads);
        token.ThrowIfCancellationRequested();
        var blocks = new BlockLayout(grid, blockSize, minimumDistanceTiles);
        var anchors = new Layer<byte>(grid);
        GenerationScheduler.Run([new GenerationStep("poisson", [], blocks.Count,
            (i, cancellation) => Fill(anchors, blocks[i], minimumDistanceTiles, seed, cancellation))], threads, token);
        return anchors;
    }

    // Linear in the number of cells intersecting each expanded block. Only the owner writes.
    private static void Fill(Layer<byte> anchors, Block block, int side, ulong seed, CancellationToken token)
    {
        int left = block.ReadLeft / side, top = block.ReadTop / side;
        int width = (block.ReadRight - 1) / side - left + 1;
        int height = (block.ReadBottom - 1) / side - top + 1;
        var cells = new Candidate[checked(width * height)];
        for (int i = 0; i < cells.Length; i++)
        {
            token.ThrowIfCancellationRequested();
            cells[i] = Propose(anchors.Grid, seed, side, left + i % width, top + i / width);
        }
        for (int i = 0; i < cells.Length; i++)
        {
            token.ThrowIfCancellationRequested();
            var point = cells[i];
            if (point.X < block.Left || point.X >= block.Right || point.Y < block.Top || point.Y >= block.Bottom)
                continue;
            if (Wins(cells, width, height, i, side))
                anchors[point.X, point.Y] = 1;
        }
    }

    private static Candidate Propose(Grid grid, ulong seed, int side, int column, int row)
    {
        var random = new RandomStream(seed, "poisson-v1", ((ulong)row << 32) | (uint)column);
        int x = column * side, y = row * side;
        x += (int)(random.Next() % (uint)Math.Min(side, grid.Width - x));
        y += (int)(random.Next() % (uint)Math.Min(side, grid.Height - y));
        return new(x, y, random.Next());
    }

    // Compare raw proposals even when a rival itself loses. No traversal order propagates.
    private static bool Wins(Candidate[] cells, int width, int height, int index, int side)
    {
        var point = cells[index];
        int column = index % width, row = index / width;
        for (int y = Math.Max(0, row - 1); y <= Math.Min(height - 1, row + 1); y++)
            for (int x = Math.Max(0, column - 1); x <= Math.Min(width - 1, column + 1); x++)
            {
                var other = cells[y * width + x];
                if (other.Priority < point.Priority)
                    continue;
                if (other.Priority == point.Priority && (other.Y, other.X).CompareTo((point.Y, point.X)) >= 0)
                    continue;
                long dx = other.X - point.X, dy = other.Y - point.Y;
                if (dx * dx + dy * dy < (long)side * side)
                    return false;
            }
        return true;
    }
}
