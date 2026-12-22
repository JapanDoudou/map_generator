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

public static class GenerationPipeline
{
    public static string FirstStage => StagePreview.FirstStage;

    public static (NaturalTerrain Terrain, NaturalNetwork Network) Run(WorldProfile profile,
        StageObserver? observer = null, int threads = 0, int blockSize = 64, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        var preview = observer == null ? null : new StagePreview(profile.Grid, observer, token);
        var terrain = NaturalTerrain.Generate(profile, threads, blockSize, preview, token);
        var network = NaturalNetwork.Build(profile, terrain, token);
        preview?.Network(network);
        token.ThrowIfCancellationRequested();
        return (terrain, network);
    }
}
