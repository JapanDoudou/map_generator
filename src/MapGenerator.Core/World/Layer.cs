using System;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace MapGenerator.Core;

public sealed class Layer<T> where T : unmanaged, INumber<T>
{
    private readonly T[] cells;
    public Grid Grid { get; }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1000", Justification = "Estimate storage from T before allocating the layer.")]
    public static long RequiredBytes(Grid grid) => (long)grid.Count * Unsafe.SizeOf<T>();

    public Layer(Grid grid, long budgetBytes = long.MaxValue)
    {
        MemoryBudget.Check(RequiredBytes(grid), budgetBytes);
        Grid = grid;
        cells = new T[grid.Count];
    }

    public T this[int x, int y]
    {
        get => cells[Grid.Index(x, y)];
        set => cells[Grid.Index(x, y)] = value;
    }
}

internal static class MemoryBudget
{
    internal static void Check(long required, long available)
    {
        if (required > available)
            throw new ArgumentException($"Layers require {required} bytes, budget is {available} bytes.");
    }
}
