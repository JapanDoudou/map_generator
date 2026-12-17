using System.Numerics;

namespace MapGenerator.Core;

public sealed class Layer<T>(Grid grid) where T : unmanaged, INumber<T>
{
    private readonly T[] cells = new T[grid.Count];
    public Grid Grid => grid;

    public T this[int x, int y]
    {
        get => cells[grid.Index(x, y)];
        set => cells[grid.Index(x, y)] = value;
    }
}
