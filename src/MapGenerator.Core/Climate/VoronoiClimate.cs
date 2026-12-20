using System;

namespace MapGenerator.Core;

// Multiplicatively weighted Voronoi in normalized coordinates. O(tiles * sites), at most 64 sites.
internal sealed class VoronoiClimate : IClimateModel
{
    private readonly record struct Site(double X, double Y, double Weight, double Heat, double Moisture);
    private readonly Site[] sites;
    private readonly FractalNoise horizontal;
    private readonly FractalNoise vertical;
    private readonly Grid grid;
    private readonly double warp;
    private readonly double blend;

    internal VoronoiClimate(WorldProfile profile)
    {
        grid = profile.Grid;
        var settings = profile.Climate;
        var stream = new RandomStream(profile.Seed, "regional.v1");
        horizontal = new(new PerlinNoise(stream.Next()).Sample, 4);
        vertical = new(new PerlinNoise(stream.Next()).Sample, 4);
        sites = new Site[settings.Regions];
        double spacing = 1 / Math.Sqrt(sites.Length);
        warp = spacing * settings.WarpPercent / 75;
        blend = spacing * spacing * settings.Transition / 100;
        double contrast = settings.Diversity / 100.0;
        for (int i = 0; i < sites.Length; i++)
        {
            double weight = 1 + (Unit() - 0.5) * settings.RegionSpread / 60;
            sites[i] = new(Unit(), Unit(), weight, 10 + (Unit() - 0.5) * 62 * contrast,
                50 + (Unit() - 0.5) * 100 * contrast);
        }

        double Unit() => (stream.Next() >> 11) / 9007199254740992.0;
    }

    public (double Celsius, double Humidity) Sample(int x, int y)
    {
        double u = (x + 0.5) / grid.Width, v = (y + 0.5) / grid.Height;
        double px = u + warp * horizontal.Sample(u * 5, v * 5);
        double py = v + warp * vertical.Sample(u * 5, v * 5);
        Span<double> distance = stackalloc double[sites.Length];
        int nearest = 0;
        for (int i = 0; i < sites.Length; i++)
        {
            double dx = px - sites[i].X, dy = py - sites[i].Y;
            distance[i] = (dx * dx + dy * dy) * sites[i].Weight;
            if (distance[i] < distance[nearest])
                nearest = i;
        }
        if (blend == 0)
            return (sites[nearest].Heat, sites[nearest].Moisture);

        double heat = 0, moisture = 0, total = 0;
        for (int i = 0; i < sites.Length; i++)
        {
            double gap = distance[i] - distance[nearest];
            if (gap >= blend)
                continue;
            double weight = 1 - gap / blend;
            weight *= weight;
            heat += sites[i].Heat * weight;
            moisture += sites[i].Moisture * weight;
            total += weight;
        }
        return (heat / total, moisture / total);
    }
}
