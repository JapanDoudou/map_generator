using System;
using System.Threading;

namespace MapGenerator.Core;

internal static class MoistureTransport
{
    // One upwind sweep. Two crosswind buffers diffuse moisture between neighboring
    // tracks without depending on traversal order within a front. O(width * height).
    internal static Layer<float> Compute(ClimateSettings settings, Layer<short> bed, DrainageMap water, CancellationToken token)
    {
        var grid = bed.Grid;
        var rain = new Layer<float>(grid);
        bool horizontal = settings.Wind is WindDirection.West or WindDirection.East;
        int direction = settings.Wind is WindDirection.West or WindDirection.North ? 1 : -1;
        int length = horizontal ? grid.Width : grid.Height;
        int width = horizontal ? grid.Height : grid.Width;
        var previous = new double[width];
        var current = new double[width];
        double decay = Math.Exp(-1.0 / settings.TransportTiles);
        for (int step = 0; step < length; step++)
        {
            token.ThrowIfCancellationRequested();
            int along = direction == 1 ? step : length - 1 - step;
            for (int i = 0; i < width; i++)
            {
                int x = horizontal ? along : i;
                int y = horizontal ? i : along;
                if (water.IsOcean(x, y) || water.IsLake(x, y))
                {
                    current[i] = settings.Evaporation;
                    continue;
                }
                double upwind = 0.6 * previous[i] + 0.2 * previous[Math.Max(0, i - 1)]
                    + 0.2 * previous[Math.Min(width - 1, i + 1)];
                double supply = upwind * decay;
                int ahead = along + direction;
                int rise = 0;
                if ((uint)ahead < length)
                {
                    int next = horizontal ? bed[ahead, i] : bed[i, ahead];
                    rise = Math.Max(0, next - bed[x, y]);
                }
                // Condensation on the windward slope removes vapor before the crest.
                double condensed = supply * (1 - Math.Exp(-rise * settings.MountainEffect / 125000.0));
                current[i] = supply - condensed;
                rain[x, y] = (float)Math.Min(100, 12 + supply * 0.75 + condensed);
            }
            (previous, current) = (current, previous);
        }
        return rain;
    }
}
