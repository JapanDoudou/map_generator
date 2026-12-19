using MapGenerator.Core;
using static Assertions;

internal static class GridChecks
{
    internal static void Run()
    {
        var grid = new Grid(7, 3, 2, 4);
        var layer = new Layer<int>(grid);
        foreach (int y in new[] { 0, 2 })
            foreach (int x in new[] { 0, 6 })
                layer[x, y] = y * 7 + x + 1;
        Check(layer[0, 0] == 1 && layer[6, 0] == 7 && layer[0, 2] == 15 && layer[6, 2] == 21, "MG-005 corners");
        Check(grid.ToUnits(5) == 10 && grid.ToMeters(5) == 20, "MG-005 scale");
        foreach (var (x, y) in new[] { (7, 0), (-1, 1), (0, 3), (0, -1) })
            Reject<ArgumentOutOfRangeException>(() => layer[x, y] = 0, "MG-005 bounds");
        Reject<ArgumentOutOfRangeException>(() => _ = new Grid(0, 1), "MG-005 size");
        Reject<ArgumentOutOfRangeException>(() => _ = new Grid(int.MaxValue, 2), "MG-005 overflow");
        Reject<ArgumentOutOfRangeException>(() => _ = new Grid(1, 1, double.NaN), "MG-005 scale");

        var large = new Grid(4096, 4096);
        const long bytes = 64L * 1024 * 1024;
        Check(Layer<float>.RequiredBytes(large) == bytes, "MG-009 64 MiB");
        Check(Layer<byte>.RequiredBytes(grid) == 21, "MG-009 bytes");
        long before = GC.GetAllocatedBytesForCurrentThread();
        Reject<ArgumentException>(() => _ = new Layer<float>(large, bytes - 1), "MG-009 budget");
        Check(GC.GetAllocatedBytesForCurrentThread() - before < bytes, "MG-009 before allocation");
        Check(new Layer<int>(grid, 84)[6, 2] == 0, "MG-009 exact budget");
    }
}
