using MapGenerator.Core;
using static Assertions;

internal static class StageChecks
{
    internal static void Run()
    {
        var profile = new WorldProfile
        {
            Seed = 77,
            Climate = new(Forest: 0),
            Grid = new(239, 211),
            Continents = new(3, 3),
            CitiesPerContinent = 2,
            Connections = new() { Preset = ConnectionPreset.Partial }
        };
        var baseline = GenerationPipeline.Run(profile);
        var items = baseline.Entities.Items;
        Check(items.Count(e => e.Model.Key is "house" or "city" or "village") == 15, "MG-046 reservations and witnesses");
        var houses = items.Where(item => item.Model.Key == "house").ToArray();
        Check(houses.Length == 6 && houses.All(item => ReferenceEquals(item.Model, houses[0].Model)), "MG-046 shared model");
        foreach (var house in houses)
        {
            var area = house.Area;
            for (int y = area.Y; y < area.Bottom; y++)
                for (int x = area.X; x < area.Right; x++)
                {
                    var occupants = baseline.Entities.At(x, y);
                    Check(occupants.Count == 2 && occupants.Contains(house) && !baseline.Network.Gates.Contains(new(x, y)), "MG-046 nested");
                }
        }
        Check(GenerationPipeline.Run(profile with { CitiesPerContinent = 0 }).Entities.Items.All(e =>
            e.Model.Key is "rock" or "outcrop" or "berry" or "iron"), "MG-046 empty");
        string[] names = ["Relief", "Sources", "Rivières", "Température", "Biomes", "Ponts", "Villes et routes", "Entités"];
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
            Check(result.Entities.Items.OrderBy(e => e.Id).SequenceEqual(items.OrderBy(e => e.Id)), "MG-046 replay");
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
