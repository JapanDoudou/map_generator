using MapGenerator.Core;
using static Assertions;

internal static class StageChecks
{
    internal static void Run()
    {
        var profile = new WorldProfile
        {
            Seed = 77,
            Grid = new(239, 211),
            Continents = new(3, 3),
            CitiesPerContinent = 2,
            Connections = new() { Preset = ConnectionPreset.Partial }
        };
        var baseline = GenerationPipeline.Run(profile);
        string[] names = ["Relief", "Sources", "Rivières", "Température", "Biomes", "Ponts", "Villes et routes"];
        foreach (int threads in new[] { 1, 2, 4, 0 })
        {
            int count = 0;
            var elapsed = TimeSpan.Zero;
            byte[] previous = [];
            var result = GenerationPipeline.Run(profile, (stage, pixels) =>
            {
                Check(stage.Name == names[count++] && stage.Index == count && stage.Total == names.Length, "MG-099 order");
                Check(stage.Percent == count * 100 / names.Length && stage.Duration >= TimeSpan.Zero &&
                    stage.Elapsed == elapsed + stage.Duration, "MG-099 timing");
                elapsed = stage.Elapsed;
                Check(stage.Width == 239 && stage.Height == 211 && pixels.Length == 239 * 211 * 3 &&
                    !pixels.SequenceEqual(previous), "MG-099 image");
                previous = pixels.ToArray();
            }, threads, 31);
            Check(count == names.Length && result.Network.Cells.SequenceEqual(baseline.Network.Cells) &&
                TerrainPalette.RenderBiomes(result.Terrain).SequenceEqual(TerrainPalette.RenderBiomes(baseline.Terrain)), "MG-099 batch");
        }
        using var cancel = new CancellationTokenSource();
        int calls = 0;
        Reject<OperationCanceledException>(() => GenerationPipeline.Run(profile, (_, _) =>
        {
            calls++;
            cancel.Cancel();
        }, token: cancel.Token), "MG-099 cancel");
        Check(calls == 1, "MG-099 stale preview");
        Reject<FormatException>(() => GenerationPipeline.Run(profile, (_, _) => throw new FormatException()), "MG-099 observer");
    }
}
