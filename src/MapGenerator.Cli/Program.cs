using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using MapGenerator.Core;

try
{
    switch (args)
    {
        case []:
            Console.WriteLine(ProductInfo.Name);
            return 0;
        case ["profile", var source, var destination]:
            var profile = ProfileJson.Read(File.ReadAllText(source));
            File.WriteAllText(destination, ProfileJson.Write(profile));
            return 0;
        case ["terrain", var input, var prefix]:
            var settings = ProfileJson.Read(File.ReadAllText(input));
            var (terrain, network, entities) = GenerationPipeline.Run(settings);
            TerrainPreview.Save(terrain, settings.Terrain, network, entities, prefix);
            int cities = network.Sites.Count(s => s.Kind == SettlementKind.City);
            int ruins = network.Landmarks.Count(s => s.Kind == LandmarkKind.Ruin);
            Console.WriteLine($"continents={terrain.Relief.Land.Count} biomes={terrain.Biomes.Count} bridges={terrain.Bridges.Count} " +
                $"cities={cities} villages={network.Sites.Count - cities} roadTiles={network.Cells.Count} " +
                $"caves={network.CaveCount} dungeons={network.Dungeons.Count} underground={network.Dungeons.Count(d => d.CaveNumber != null)} " +
                $"camps={network.Camps.Count} isolated={network.Camps.Count(c => !c.Connected)} " +
                $"ruins={ruins} monuments={network.Landmarks.Count - ruins}");
            return 0;
        case ["network"]:
            Console.WriteLine(SampleNetwork.Build(SampleMap.Create()).GraphJson);
            return 0;
        case ["sample", var image]:
            SamplePreview.Save(SampleMap.Create(), image);
            return 0;
        default:
            Console.Error.WriteLine("Usage: profile <input.json> <output.json> | sample <map.ppm> | network | terrain <profile.json> <prefix>");
            return 2;
    }
}
catch (Exception error) when (error is JsonException or ArgumentException or IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine($"{error.GetType().Name}: {error.Message}");
    return 1;
}
