using MapGenerator.Core;

internal static class CityChecks
{
    internal static void Run()
    {
        var profile = new CityProfile { Side = 48 };
        Check(CityProfile.Read(profile.Write()) == profile);
        Check(ProfileJson.Read(ProfileJson.Write(new() { City = profile })).City == profile);
        foreach (int relief in new[] { 0, 1, 2 })
        {
            var preview = CityPreview.Generate(profile with { Side = 33 }, 77, relief, Enum.GetValues<Heading>());
            Check(preview.Layout.Streets.Contains(new(32, 16)) && preview.Layout.Streets.Contains(new(16, 32)));
        }
        Assertions.Reject<OperationCanceledException>(() => CityPreview.Generate(profile, 77, 1, [], new(true)), "MG-100 cancel");
        Assertions.Reject<System.Text.Json.JsonException>(() => CityProfile.Read("{}"), "MG-100 version required");
        Assertions.Reject<System.Text.Json.JsonException>(() => CityProfile.Read("""{"version":1,"extra":2}"""), "MG-100 unknown");
        foreach (var invalid in new[] { profile with { Side = 31 }, profile with { PlazaSide = 25 },
            profile with { Streets = -1 }, profile with { Buildings = 101 }, profile with { Slope = -1 },
            profile with { Version = 2 } })
            Assertions.Reject<ArgumentException>(invalid.Validate, "MG-100 invalid profile");
    }

    private static void Check(bool success) => Assertions.Check(success, "MG-100 city regression");
}
