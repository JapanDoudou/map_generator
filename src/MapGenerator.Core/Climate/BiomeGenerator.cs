using System;
using System.Linq;
using System.Threading;

namespace MapGenerator.Core;

public sealed record BiomeMap(Layer<byte> Types, int Count, Layer<byte> Regions);

public static class BiomeGenerator
{
    // Zero is reserved for ocean and lake. Ties use the first climate anchor.
    private static readonly (int Heat, int Moisture, int Forest)[] Anchors =
    [
        default, (-14, 55, 0), (3, 73, 45), (14, 38, 15), (30, 10, 0),
        (15, 75, 75), (27, 45, 28), (28, 90, 93)
    ];

    private const byte Desert = 4;
    private const byte Savanna = 6;

    internal static int TypeCount => Anchors.Length - 1;

    // O(land * regions + grid * passes). Vote once per region before synchronous smoothing.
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
                owners[x, y] = (byte)(1 + regions.Owner(x, y));
                types[x, y] = Choose(x, y);
                areas[types[x, y]]++;
            }
        }
        candidates = candidates.OrderByDescending(id => areas[id]).Take(target).ToArray();

        var votes = new int[settings.Regions + 1, Anchors.Length];
        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
            {
                if (types[x, y] == 0)
                    continue;
                if (!candidates.AsSpan().Contains(types[x, y]))
                    types[x, y] = Choose(x, y);
                votes[owners[x, y], types[x, y]]++;
            }
        }
        ApplyRegionalVote(types, owners, votes, climate, token);
        RestoreDryBiomes(types, candidates, climate, token);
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
        return new(types, target, owners);

        byte Choose(int x, int y)
        {
            var bias = regions.Bias((byte)(owners[x, y] - 1));
            var sample = (climate.TemperatureC[x, y] + bias.Heat, climate.Humidity[x, y] + bias.Moisture, (int)climate.Forest[x, y]);
            double best = double.MaxValue;
            byte winner = 0;
            foreach (int id in candidates)
            {
                double score = Distance(sample, Anchors[id]);
                if (score < best || (score == best && id < winner))
                {
                    best = score;
                    winner = (byte)id;
                }
            }
            return winner;
        }
    }

    // A type can be compatible without winning a nearest-anchor vote, e.g. a cold desert.
    private static void RestoreDryBiomes(Layer<byte> types, int[] candidates, ClimateMap climate, CancellationToken token)
    {
        bool needsDesert = candidates.Contains(Desert);
        bool needsSavanna = candidates.Contains(Savanna);
        var grid = types.Grid;
        for (int y = 0; y < grid.Height && (needsDesert || needsSavanna); y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
            {
                if (types[x, y] == Desert)
                    needsDesert = false;
                if (types[x, y] == Savanna)
                    needsSavanna = false;
            }
        }
        if (!needsDesert && !needsSavanna)
            return;

        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
            {
                if (types[x, y] == 0)
                    continue;
                int moisture = climate.Humidity[x, y];
                if (needsDesert && moisture <= 30 && climate.Forest[x, y] <= 16)
                    types[x, y] = Desert;
                else if (needsSavanna && climate.TemperatureC[x, y] >= 15 && moisture is >= 35 and <= 55)
                    types[x, y] = Savanna;
            }
        }
    }

    private static void ApplyRegionalVote(Layer<byte> types, Layer<byte> owners, int[,] votes, ClimateMap climate, CancellationToken token)
    {
        var dominant = new byte[votes.GetLength(0)];
        for (int region = 1; region < dominant.Length; region++)
            for (byte id = 1; id < Anchors.Length; id++)
                if (votes[region, id] > votes[region, dominant[region]])
                    dominant[region] = id;

        var grid = types.Grid;
        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
            {
                byte local = types[x, y], preferred = dominant[owners[x, y]];
                if (local == preferred)
                    continue;
                // Keep strong local matches. The regional preference is bounded even for distant anchors.
                double gap = Distance(Anchors[local], Anchors[preferred]);
                var sample = ((int)climate.TemperatureC[x, y], (int)climate.Humidity[x, y], (int)climate.Forest[x, y]);
                double penalty = Distance(sample, Anchors[preferred]) - Distance(sample, Anchors[local]);
                if (penalty <= Math.Min(2200, 0.8 * gap))
                    types[x, y] = preferred;
            }
        }
    }

    private static double Distance((int Heat, int Moisture, int Forest) a, (int Heat, int Moisture, int Forest) b)
    {
        double dt = 3 * (a.Heat - b.Heat);
        double dh = a.Moisture - b.Moisture;
        double df = (a.Forest - b.Forest) * 0.45;
        return dt * dt + dh * dh + df * df;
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
