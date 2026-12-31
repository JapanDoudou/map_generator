using System.Collections.Generic;
using System;
using System.Threading;

namespace MapGenerator.Core;

public sealed record NaturalTerrain(Heightmap Relief, DrainageMap Water, Layer<int> Downstream, RunoffMap Runoff, RiverMap Rivers,
    RiverCurrents Currents, ClimateMap Climate, BiomeMap Biomes, ConnectionPlan Connections, IReadOnlyList<CoastalBridge> Bridges,
    CoastMap Coast, WetlandMap Wetlands, TerritoryMap Territories)
{
    public FrontierMap Frontiers { get; private init; } = FrontierMap.Empty;
    public ProgressionSettings? Progression { get; init; }

    public static NaturalTerrain Generate(WorldProfile profile, int threads = 0, int blockSize = 64, CancellationToken token = default)
        => Generate(profile, threads, blockSize, null, token);

    internal static NaturalTerrain Generate(WorldProfile profile, int threads, int blockSize, StagePreview? preview, CancellationToken token)
    {
        var relief = HeightmapGenerator.Generate(profile, threads, blockSize, token);
        preview?.Relief(relief, profile.Terrain);
        var connections = profile.Connections.Resolve(relief.Land.Count);
        var water = PriorityFlood.Compute(relief.Elevation, profile.Terrain.SeaLevelMeters, token: token);
        var downstream = FlowDirections.Compute(water, profile.Seed, profile.Hydrology.MeanderPercent, token);
        var settings = profile.Hydrology;
        var runoff = Core.Runoff.Compute(downstream, relief.Elevation, profile.Terrain.SeaLevelMeters,
            settings.MinimumBasinTiles, settings.MinimumHeightMeters, uniformRainfall: (ushort)settings.Rainfall, token: token);
        preview?.Sources(water, runoff);
        var rivers = RiverCarver.Carve(relief, downstream, runoff, settings, profile.Terrain.SeaLevelMeters, token);
        var final = relief with { Elevation = rivers.Bed };
        if (LandComponents.Count(final.Elevation, profile.Terrain, token) != new LandCount(relief.Land.Count, 0))
            throw new InvalidOperationException("Rivers: incision changed the continental count.");
        VerifyDrainage(rivers, water, profile.Terrain.SeaLevelMeters, token);
        var currents = RiverCurrents.Compute(rivers, downstream, water.Surface, settings, token);
        preview?.Rivers(rivers, currents);
        var climate = ClimateGenerator.Compute(profile, final.Elevation, water, rivers.Footprint, token);
        preview?.Climate(climate, water, rivers);
        var biomes = BiomeGenerator.Compute(profile, climate, water, token);
        preview?.Biomes(biomes, rivers);
        var territories = TerritoryMap.Compute(biomes.Types, final.Elevation, profile.Terrain, token);
        var coast = CoastMap.Compute(final.Elevation, water, rivers.Footprint, token);
        var wetlands = WetlandMap.Compute(final.Elevation, water, rivers.Footprint, climate.Humidity, token);
        var bridges = BridgePlanner.Reserve(final, water, rivers.Footprint, connections, profile.Bridges, token);
        preview?.Bridges(bridges);
        var terrain = new NaturalTerrain(final, water, downstream, runoff, rivers, currents, climate, biomes, connections, bridges,
            coast, wetlands, territories)
        { Progression = profile.Progression };
        if (profile.Progression == null)
            return terrain;
        profile.Progression.CheckTerrain(terrain, token);
        var frontiers = FrontierMap.Reserve(profile.Progression, territories, final.Elevation, rivers.Footprint, bridges, token);
        return terrain with { Frontiers = frontiers };
    }

    private static void VerifyDrainage(RiverMap rivers, DrainageMap water, short sea, CancellationToken token)
    {
        // Routing follows the free surface of filled channels, not the excavated bottom.
        var grid = rivers.Bed.Grid;
        var filled = new Layer<short>(grid);
        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
                filled[x, y] = rivers.Footprint[x, y] == 0 ? rivers.Bed[x, y] : water.Surface[x, y];
        }
        var drainage = PriorityFlood.Compute(filled, sea, token: token);
        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
                if (drainage.Surface[x, y] != water.Surface[x, y] || drainage.Kind[x, y] != water.Kind[x, y])
                    throw new InvalidOperationException($"Rivers: drainage changed at ({x},{y}).");
        }
    }
}
