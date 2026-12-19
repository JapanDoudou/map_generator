using MapGenerator.Core;
using static Assertions;

internal static class EditorTerrainChecks
{
    internal static void Run()
    {
        var profile = new WorldProfile { Grid = new(97, 83), Seed = 77 };
        var baseline = HeightmapGenerator.Generate(profile);
        var smooth = HeightmapGenerator.Generate(profile with { Terrain = new(CoastRoughness: 0) });
        var plains = HeightmapGenerator.Generate(profile with { Terrain = new(MountainStrength: 0) });
        int moved = 0, lowered = 0;
        for (int y = 0; y < 83; y++)
            for (int x = 0; x < 97; x++)
            {
                if (baseline.Land.Regions[x, y] != smooth.Land.Regions[x, y])
                    moved++;
                Check(baseline.Land.Regions[x, y] == plains.Land.Regions[x, y], "MG-087 stable coast");
                if (baseline.Elevation[x, y] > plains.Elevation[x, y])
                    lowered++;
            }
        Check(moved > 100 && lowered > 100, "MG-087 controls affect terrain");
        Reject<ArgumentException>(() => (profile with { Terrain = new(CoastRoughness: double.NaN) }).Validate(), "MG-087 coast");
        Reject<ArgumentException>(() => (profile with { Terrain = new(MountainStrength: -1) }).Validate(), "MG-087 mountains");
    }
}
