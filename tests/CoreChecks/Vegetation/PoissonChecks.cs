using MapGenerator.Core;
using static Assertions;

internal static class PoissonChecks
{
    internal static void Run()
    {
        var grid = new Grid(83, 59);
        var reference = Points(PoissonDisk.Sample(grid, 77, 6, 1, 83));
        Check(reference.Count > 30, "MG-057 nonempty distribution");
        Check(!reference.SequenceEqual(Points(PoissonDisk.Sample(grid, 78, 6))), "MG-057 seed");
        bool across = false;
        foreach (var a in reference)
            foreach (var b in reference)
            {
                if (a == b)
                    continue;
                int dx = a.X - b.X, dy = a.Y - b.Y;
                int squared = dx * dx + dy * dy;
                Check(squared >= 36, "MG-057 minimum separation");
                if (a.X / 13 != b.X / 13 && squared < 100)
                    across = true;
            }
        Check(across, "MG-057 neighbors across seam");
        foreach (int side in new[] { 3, 13, 64 })
            foreach (int threads in new[] { 1, 2, 4, 0 })
                Check(reference.SequenceEqual(Points(PoissonDisk.Sample(grid, 77, 6, threads, side))), "MG-057 partitions");
        Check(Points(PoissonDisk.Sample(grid, 77, 1)).Count == grid.Count, "MG-057 equality allowed");
        Check(Points(PoissonDisk.Sample(grid, 77, int.MaxValue)).Count == 1, "MG-057 clipped cell");
        Reject<ArgumentOutOfRangeException>(() => PoissonDisk.Sample(grid, 77, 0), "MG-057 radius");
        Reject<OperationCanceledException>(() => PoissonDisk.Sample(grid, 77, 6, token: new(true)), "MG-057 cancellation");
    }

    private static List<(int X, int Y)> Points(Layer<byte> layer)
    {
        var points = new List<(int, int)>();
        for (int y = 0; y < layer.Grid.Height; y++)
            for (int x = 0; x < layer.Grid.Width; x++)
                if (layer[x, y] == 1)
                    points.Add((x, y));
        return points;
    }
}
