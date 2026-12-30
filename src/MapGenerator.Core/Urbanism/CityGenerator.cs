using System;
using System.Collections.Generic;
using System.Threading;

namespace MapGenerator.Core;

public sealed record CityGenerationRequest(CityProfile Profile, ulong Seed, int Number, TileArea Area,
    Layer<short> Elevation, IReadOnlyList<Gate> Gates);

public sealed record CityLayout(TileArea Plaza, IReadOnlySet<RoadPoint> Footprint, IReadOnlySet<RoadPoint> Streets,
    IReadOnlyList<IReadOnlyList<RoadPoint>> Blocks, IReadOnlyList<TileArea> Parcels, IReadOnlyList<WorldEntity> Houses);

public static class CityGenerator
{
    internal static readonly RoadPoint[] Steps = [new(0, -1), new(1, 0), new(0, 1), new(-1, 0)];

    public static CityLayout Generate(CityGenerationRequest request, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(request);
        request.Profile.Validate();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(request.Number);
        var area = request.Area;
        if (!area.Fits(request.Elevation.Grid) || area.Width != request.Profile.Side || area.Height != area.Width)
            throw new ArgumentException($"Ville {request.Number} hors grille ou de taille incorrecte {area}.");
        var plaza = FindPlaza(request, token);
        var streets = new StreetPlanner(request, token).Trace(plaza);
        var footprint = CityFootprint.Grow(area, streets, token);
        var blocks = CityBlocks.Find(area, streets, footprint, token);
        var lots = ParcelPlanner.Divide(request, blocks, streets, token);
        int count = (lots.Count * request.Profile.Buildings + 50) / 100;
        return new(plaza, footprint, streets, blocks.AsReadOnly(), lots.ConvertAll(h => h.Area).AsReadOnly(),
            ParcelPlanner.Settle(lots.GetRange(0, count), plaza, request.Number));
    }

    // Compare total internal rise around the centre. The margin leaves room for houses.
    private static TileArea FindPlaza(CityGenerationRequest request, CancellationToken token)
    {
        var a = request.Area;
        int size = request.Profile.PlazaSide;
        int offset = (a.Width - size) / 2;
        int radius = Math.Min(offset - 6, a.Width / 10);
        var best = new TileArea();
        long minimum = long.MaxValue;
        var heights = request.Elevation;
        for (int dy = -radius; dy <= radius; dy++)
        {
            token.ThrowIfCancellationRequested();
            for (int dx = -radius; dx <= radius; dx++)
            {
                var square = new TileArea(a.X + offset + dx, a.Y + offset + dy, size, size);
                long rise = 0;
                for (int y = square.Y; y < square.Bottom; y++)
                    for (int x = square.X; x < square.Right; x++)
                    {
                        if (x > square.X)
                            rise += Math.Abs(heights[x, y] - heights[x - 1, y]);
                        if (y > square.Y)
                            rise += Math.Abs(heights[x, y] - heights[x, y - 1]);
                    }
                long cost = rise * request.Profile.Slope + (dx * dx + dy * dy) * size * size;
                if (cost < minimum)
                    (minimum, best) = (cost, square);
            }
        }
        return best;
    }
}

internal static class CityBlocks
{
    internal static List<IReadOnlyList<RoadPoint>> Find(TileArea area, HashSet<RoadPoint> streets,
        HashSet<RoadPoint> footprint, CancellationToken token)
    {
        var seen = new HashSet<RoadPoint>(streets);
        var blocks = new List<IReadOnlyList<RoadPoint>>();
        for (int y = area.Y; y < area.Bottom; y++)
            for (int x = area.X; x < area.Right; x++)
            {
                if (!footprint.Contains(new(x, y)) || !seen.Add(new(x, y)))
                    continue;
                var block = new List<RoadPoint> { new(x, y) };
                for (int i = 0; i < block.Count; i++)
                {
                    token.ThrowIfCancellationRequested();
                    foreach (var step in CityGenerator.Steps)
                    {
                        var next = new RoadPoint(block[i].X + step.X, block[i].Y + step.Y);
                        if (!footprint.Contains(next))
                            continue;
                        if (seen.Add(next))
                            block.Add(next);
                    }
                }
                blocks.Add(block.AsReadOnly());
            }
        return blocks;
    }
}
