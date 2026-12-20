using MapGenerator.Core;
using static Assertions;

internal static class RiverChecks
{
    internal static void Run()
    {
        CheckGenerated();
        var grid = new Grid(9, 8);
        var heights = new Layer<short>(grid);
        var regions = new Layer<int>(grid);
        var next = new Layer<int>(grid);
        var runoff = new RunoffMap(new(grid), new(grid));
        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 9; x++)
            {
                next[x, y] = -1;
                if (y == 7)
                    continue;
                regions[x, y] = 1;
                heights[x, y] = 50;
            }
        runoff.Sources[3, 1] = runoff.Sources[5, 1] = 1;
        runoff.Discharge[3, 1] = runoff.Discharge[5, 1] = 4;
        next[3, 1] = next[5, 1] = 22;
        heights[5, 1] = 17;
        heights[4, 3] = 9;
        heights[4, 6] = 1;
        for (int y = 2; y <= 6; y++)
        {
            next[4, y] = (y + 1) * 9 + 4;
            runoff.Discharge[4, y] = y == 6 ? 500 : 10;
        }
        var settings = new HydrologySettings(RiverDischarge: 10, MaximumWidthTiles: 5, BedDepthMeters: 3);
        var relief = new Heightmap(new(1, regions), heights);
        var result = RiverCarver.Carve(relief, next, runoff, settings, 0);
        Check(result.Width[3, 1] == 1 && result.Width[4, 2] == 3 && result.Width[4, 6] == 5, "MG-039 widths");
        Check(result.Footprint[3, 3] == 3 && result.Footprint[2, 3] == 0 && result.Footprint[2, 6] == 5, "MG-039 banks");
        Check(result.Footprint[4, 7] == 0 && result.Bed[4, 7] == 0, "MG-039 outlet");
        Check(result.Bed[4, 2] == 14 && result.Bed[4, 3] == 6 && result.Bed[4, 4] == 6, "MG-039 tributary and saddle");
        Check(result.Bed[4, 6] == 1 && heights[4, 4] == 50 && result.Bed[0, 0] == 50, "MG-039 dry land and input");
        var limited = RiverCarver.Carve(relief, next, runoff, settings with { MinimumHeightMeters = 16 }, 0);
        Check(limited.Bed[5, 1] == 16 && limited.Bed[4, 2] == 16, "MG-039 source floor");
        Reject<OperationCanceledException>(() => RiverCarver.Carve(relief, next, runoff, settings, 0, new(true)), "MG-039 cancel");
        Reject<ArgumentException>(() => RiverCarver.Carve(relief, new(new Grid(1, 1)), runoff, settings, 0), "MG-039 shape");
        next[4, 6] = 0;
        Reject<ArgumentException>(() => RiverCarver.Carve(relief, next, runoff, settings, 0), "MG-039 non-neighbor");
        runoff.Discharge[4, 2] = 0;
        Reject<ArgumentException>(() => RiverCarver.Carve(relief, next, runoff, settings, 0), "MG-039 no flow");
        runoff.Discharge[4, 2] = 10;
        next[4, 6] = 49;
        Reject<ArgumentException>(() => RiverCarver.Carve(relief, next, runoff, settings, 0), "MG-039 cycle");
        foreach (var invalid in new[] { settings with { RiverDischarge = 0 }, settings with { MaximumWidthTiles = 4 },
            settings with { MaximumWidthTiles = 17 }, settings with { BedDepthMeters = 0 } })
            Reject<ArgumentException>(() => new WorldProfile { Hydrology = invalid }.Validate(), "MG-039 settings");
    }

    private static void CheckGenerated()
    {
        var profile = new WorldProfile
        {
            Seed = 77,
            Grid = new(137, 103),
            Continents = new(3, 3),
            Hydrology = new(12, 150, RiverDischarge: 35)
        };
        var original = HeightmapGenerator.Generate(profile);
        var terrain = NaturalTerrain.Generate(profile, 1, 23);
        var grid = profile.Grid;
        int carved = 0;
        for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
            {
                short height = terrain.Relief.Elevation[x, y];
                Check(height <= original.Elevation[x, y], "MG-039 no uplift");
                if (height < original.Elevation[x, y])
                {
                    carved++;
                    Check(terrain.Rivers.Footprint[x, y] > 0 && height > 0, "MG-039 incision extent");
                }
                if (terrain.Runoff.Sources[x, y] == 0)
                    continue;
                int i = x, j = y, steps = 0;
                while (terrain.Downstream[i, j] != -1)
                {
                    Check(++steps < grid.Count && terrain.Rivers.Width[i, j] > 0, "MG-039 continuous channel");
                    int next = terrain.Downstream[i, j];
                    short bed = terrain.Relief.Elevation[i, j];
                    i = next % grid.Width;
                    j = next / grid.Width;
                    Check(terrain.Relief.Elevation[i, j] <= bed, "MG-039 descending bed");
                }
                Check(terrain.Water.IsLake(i, j) || terrain.Water.IsOcean(i, j), "MG-039 outlet type");
            }
        Check(carved > 0 && LandComponents.Count(terrain.Relief.Elevation, profile.Terrain) == new LandCount(3, 0), "MG-039 recount");
        foreach (int threads in new[] { 2, 4, 0 })
        {
            var replay = NaturalTerrain.Generate(profile, threads, 17);
            for (int y = 0; y < grid.Height; y++)
                for (int x = 0; x < grid.Width; x++)
                {
                    Check(terrain.Rivers.Footprint[x, y] == replay.Rivers.Footprint[x, y], "MG-039 width replay");
                    Check(terrain.Relief.Elevation[x, y] == replay.Relief.Elevation[x, y], "MG-039 bed replay");
                }
        }
    }
}
