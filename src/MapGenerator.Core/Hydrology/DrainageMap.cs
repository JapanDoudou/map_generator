namespace MapGenerator.Core;

public sealed class DrainageMap
{
    internal const byte Ocean = 1, Lake = 2, Dry = 3;
    internal Layer<byte> Kind { get; }
    public Layer<short> Surface { get; }

    internal DrainageMap(Grid grid)
    {
        Surface = new(grid);
        Kind = new(grid);
    }

    public bool IsOcean(int x, int y) => Kind[x, y] == Ocean;
    public bool IsLake(int x, int y) => Kind[x, y] == Lake;
}
