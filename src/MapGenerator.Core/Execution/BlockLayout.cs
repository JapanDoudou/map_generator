using System;

namespace MapGenerator.Core;

// All right and bottom bounds are exclusive, including the read margins.
public readonly record struct Block(int Left, int Top, int Right, int Bottom,
    int ReadLeft, int ReadTop, int ReadRight, int ReadBottom);

public sealed class BlockLayout
{
    private readonly Grid grid;
    private readonly int side;
    private readonly int margin;
    private readonly int columns;
    public int Count { get; }

    public BlockLayout(Grid grid, int side, int margin = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(side);
        ArgumentOutOfRangeException.ThrowIfNegative(margin);
        this.grid = grid;
        this.side = side;
        this.margin = margin;
        columns = 1 + (grid.Width - 1) / side;
        Count = columns * (1 + (grid.Height - 1) / side);
    }

    public Block this[int index]
    {
        get
        {
            if ((uint)index >= Count)
                throw new ArgumentOutOfRangeException(nameof(index));
            int x = index % columns * side, y = index / columns * side;
            int right = x + Math.Min(side, grid.Width - x);
            int bottom = y + Math.Min(side, grid.Height - y);
            return new Block(x, y, right, bottom, Math.Max(0, x - margin), Math.Max(0, y - margin),
                right + Math.Min(margin, grid.Width - right), bottom + Math.Min(margin, grid.Height - bottom));
        }
    }
}
