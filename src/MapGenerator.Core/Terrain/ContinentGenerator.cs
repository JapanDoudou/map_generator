using System;
using System.Threading;

namespace MapGenerator.Core;

public sealed record ContinentMap(int Count, Layer<int> Regions);

public static class ContinentGenerator
{
    public static ContinentMap Generate(WorldProfile profile, CancellationToken token = default)
    {
        profile.Validate();
        token.ThrowIfCancellationRequested();
        var grid = profile.Grid;
        var settings = profile.Terrain;
        var range = profile.Continents;
        var stream = new RandomStream(profile.Seed, "continents.v1");
        int count = range.Min + (int)(stream.Next() % (uint)(range.Max - range.Min + 1));
        if (grid.Width < 3 || grid.Height < 3 || (long)count * settings.MinimumArea > (grid.Width - 2) * (grid.Height - 2))
            throw new ArgumentException($"Continents: cannot fit {count} areas of {settings.MinimumArea} tiles inside the ocean border.");

        // Regions, reservations, visited cells and a priority queue with geometric capacity growth.
        MemoryBudget.Check(64L * grid.Count, profile.MemoryBudgetBytes);
        int interior = (grid.Width - 2) * (grid.Height - 2);
        int surplus = Math.Max(0, (int)(interior * 0.43) - count * settings.MinimumArea);
        for (ulong attempt = 0; attempt < 4; attempt++)
        {
            var growth = new ContinentalGrowth(profile, attempt, token);
            for (int id = 1; id <= count; id++)
            {
                // Allocate more of the spare land to the first masses, keeping every minimum.
                double share = 2.0 * (count - id + 1) / count / (count + 1.0);
                int target = settings.MinimumArea + (int)(share * surplus);
                if (!growth.Grow(id, target, id < count))
                    break;
                if (id == count)
                    return new(count, growth.Regions);
            }
        }
        throw new ArgumentException($"Continents: 4 layouts failed for {count} masses, minimum {settings.MinimumArea}, sea gap {settings.SeaGap}.");
    }
}
