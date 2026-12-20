using System;
using System.IO;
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
            var terrain = NaturalTerrain.Generate(settings);
            TerrainPreview.Save(terrain, settings.Terrain, prefix);
            Console.WriteLine($"continents={terrain.Relief.Land.Count} biomes={terrain.Biomes.Count} bridges={terrain.Bridges.Count}");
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
