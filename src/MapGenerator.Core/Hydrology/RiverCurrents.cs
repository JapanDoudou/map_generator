using System;
using System.Threading;

namespace MapGenerator.Core;

public sealed record RiverCurrents(Layer<double> GradePercent, Layer<byte> Kind)
{
    // Zero denotes a cell outside the channel axis.
    public const byte Calm = 1, Rapids = 2, Waterfall = 3;

    // O(N + L * D) for L channel cells and a window of D <= 64 tile lengths.
    public static RiverCurrents Compute(RiverMap rivers, Layer<int> downstream, Layer<short> surface,
        HydrologySettings settings, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        settings.Validate();
        var grid = rivers.Bed.Grid;
        if (grid != rivers.Width.Grid || grid != downstream.Grid || grid != surface.Grid)
            throw new ArgumentException("Currents: incompatible layer dimensions.");
        var result = new RiverCurrents(new(grid), new(grid));
        for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
            {
                token.ThrowIfCancellationRequested();
                if (rivers.Width[x, y] == 0)
                    continue;
                double grade = Measure(x, y, rivers, downstream, surface, settings.GradeDistanceTiles);
                if (!double.IsFinite(grade))
                    throw new ArgumentException($"Currents: invalid physical scale at ({x},{y}).");
                result.GradePercent[x, y] = grade;
                byte kind = grade > settings.RapidsPercent ? Rapids : Calm;
                if (grade > settings.WaterfallPercent)
                    kind = Waterfall;
                result.Kind[x, y] = kind;
            }
        return result;
    }

    private static double Measure(int x, int y, RiverMap rivers, Layer<int> downstream, Layer<short> surface, int limit)
    {
        var grid = downstream.Grid;
        double distance = 0, drop = 0;
        while (distance < limit)
        {
            int next = downstream[x, y];
            int i = next % grid.Width, j = next / grid.Width;
            if ((uint)next >= grid.Count || Math.Max(Math.Abs(i - x), Math.Abs(j - y)) != 1)
                throw new ArgumentException($"Currents: invalid direction at ({x},{y}).");
            bool outlet = downstream[i, j] == FlowDirections.Outlet;
            int height = outlet ? surface[i, j] : rivers.Bed[i, j];
            double step = i == x || j == y ? 1 : Math.Sqrt(2);
            double used = Math.Min(step, limit - distance);
            drop += (rivers.Bed[x, y] - height) * (used / step);
            distance += used;
            if (outlet)
                break;
            x = i;
            y = j;
        }
        return 100 * Math.Max(0, drop) / grid.ToMeters(distance);
    }
}
