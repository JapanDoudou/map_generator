using System;
using System.Linq;
using System.Threading;

namespace MapGenerator.Core;

public sealed record BiomeMap(Layer<byte> Types, int Count);

public static class BiomeGenerator
{
    // Zero is reserved for ocean and lake. Ties use the first climate anchor.
    private static readonly (int Heat, int Moisture, int Forest)[] Anchors =
    [
        default, (-14, 55, 0), (3, 73, 45), (14, 38, 15), (30, 10, 0),
        (15, 75, 75), (27, 45, 28), (28, 90, 93)
    ];

    internal static int TypeCount => Anchors.Length - 1;

    // O(land * regions + grid * passes). Only the Voronoi owner affects the local climate bias.
    public static BiomeMap Compute(WorldProfile profile, ClimateMap climate, DrainageMap water, CancellationToken token = default)
    {
        profile.Validate();
        token.ThrowIfCancellationRequested();
        var grid = profile.Grid;
        if (grid != climate.TemperatureC.Grid || grid != climate.Humidity.Grid || grid != climate.Forest.Grid || grid != water.Surface.Grid)
            throw new ArgumentException("Biomes require matching climate and drainage grids.");
        MemoryBudget.Check(3L * grid.Count, profile.MemoryBudgetBytes);
        var settings = profile.BiomeSettings;
        return Distribute(profile.Biomes, grid, profile.Seed, settings, new BiomeRegions(profile), climate, water, token);
    }

    private static BiomeMap Distribute(CountRange biomes, Grid grid, ulong seed, BiomeSettings settings, BiomeRegions regions,
        ClimateMap climate, DrainageMap water, CancellationToken token)
    {
        int target = biomes.Min + (int)(new RandomStream(seed, "biomes.count.v1").Next() % (uint)(biomes.Max - biomes.Min + 1));
        var owners = new Layer<byte>(grid);
        var types = new Layer<byte>(grid);
        var areas = new int[Anchors.Length];
        var candidates = Enumerable.Range(1, TypeCount).ToArray();
        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
            {
                if (water.IsOcean(x, y) || water.IsLake(x, y))
                    continue;
                owners[x, y] = regions.Owner(x, y);
                types[x, y] = Choose(x, y);
                areas[types[x, y]]++;
            }
        }
        candidates = candidates.OrderByDescending(id => areas[id]).Take(target).ToArray();
        if (areas[candidates[^1]] == 0)
            throw new ArgumentException($"Biomes: climate supports fewer than {target} types.", nameof(biomes));
        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
                if (types[x, y] != 0 && !candidates.AsSpan().Contains(types[x, y]))
                    types[x, y] = Choose(x, y);
        }
        for (int pass = 0; pass < settings.SmoothingPasses; pass++)
            types = Smooth(types, token);
        Array.Clear(areas);
        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
                areas[types[x, y]]++;
        }
        foreach (int id in candidates)
            if (areas[id] < settings.MinimumAreaTiles)
                throw new ArgumentException($"Biomes: type {id} has {areas[id]} tiles, minimum {settings.MinimumAreaTiles}.", nameof(biomes));
        return new(types, target);

        byte Choose(int x, int y)
        {
            var bias = regions.Bias(owners[x, y]);
            double best = double.MaxValue;
            byte winner = 0;
            foreach (int id in candidates)
            {
                var anchor = Anchors[id];
                double dt = 3 * (climate.TemperatureC[x, y] + bias.Heat - anchor.Heat);
                double dh = climate.Humidity[x, y] + bias.Moisture - anchor.Moisture;
                double df = (climate.Forest[x, y] - anchor.Forest) * 0.45;
                double score = dt * dt + dh * dh + df * df;
                if (score < best || (score == best && id < winner))
                {
                    best = score;
                    winner = (byte)id;
                }
            }
            return winner;
        }
    }

    private static Layer<byte> Smooth(Layer<byte> source, CancellationToken token)
    {
        var grid = source.Grid;
        var result = new Layer<byte>(grid);
        Span<int> votes = stackalloc int[Anchors.Length];
        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
            {
                if (source[x, y] == 0)
                    continue;
                votes.Clear();
                int total = 0;
                for (int j = Math.Max(0, y - 1); j <= Math.Min(grid.Height - 1, y + 1); j++)
                    for (int i = Math.Max(0, x - 1); i <= Math.Min(grid.Width - 1, x + 1); i++)
                        if (source[i, j] != 0)
                        {
                            votes[source[i, j]]++;
                            total++;
                        }
                result[x, y] = source[x, y];
                for (byte id = 1; id < votes.Length; id++)
                    if (votes[id] * 2 > total)
                        result[x, y] = id;
            }
        }
        return result;
    }
}
