using System;
using System.Threading;

namespace MapGenerator.Core;

public readonly record struct GenerationStageSnapshot(int Index, int Total, string Name, string? NextName,
    TimeSpan Duration, TimeSpan Elapsed, int Width, int Height)
{
    public int Percent => Index * 100 / Total;
}

// Row-major RGB8. The producer owns the buffer. Copy before returning to retain an image.
public delegate void StageObserver(GenerationStageSnapshot stage, ReadOnlySpan<byte> pixels);

public sealed record GenerationResult(NaturalTerrain Terrain, NaturalNetwork Network, EntityStore Entities)
{
    public WorldNames Names { get; internal init; } = WorldNames.Empty;

    public void Deconstruct(out NaturalTerrain terrain, out NaturalNetwork network) => (terrain, network) = (Terrain, Network);
}

public static class GenerationPipeline
{
    public static string FirstStage => StagePreview.FirstStage;

    public static GenerationResult Run(WorldProfile profile,
        StageObserver? observer = null, int threads = 0, int blockSize = 64, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        var preview = observer == null ? null : new StagePreview(profile.Grid, observer, token);
        var terrain = NaturalTerrain.Generate(profile, threads, blockSize, preview, token);
        var resources = ResourceSites.Survey(profile, terrain, threads, blockSize, token);
        var network = NaturalNetwork.Build(profile, terrain, token);
        preview?.Network(network);
        token.ThrowIfCancellationRequested();
        var entities = SettlementEntities.Build(profile.Grid, network, token);
        var names = WorldNames.Assign(profile, terrain.Territories, entities, network.Dungeons, token);
        var blocked = VegetationMask.Build(terrain, network, token);
        ForestGenerator.Plant(profile, terrain, blocked, entities, threads, blockSize, token);
        RockGenerator.Place(profile, terrain.Relief.Elevation, blocked, entities, threads, blockSize, token);
        resources.Place(profile, blocked, entities, token);
        entities.TallGrass = GrassGenerator.Grow(profile, terrain, blocked, token);
        preview?.Entities(entities);
        token.ThrowIfCancellationRequested();
        return new(terrain, network, entities) { Names = names };
    }
}
