using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MapGenerator.Core;

public sealed record CityProfile
{
    [JsonRequired]
    public int Version { get; init; } = 1;
    public int Side { get; init; } = 64;
    public int PlazaSide { get; init; } = 8;
    public int Streets { get; init; } = 50;
    public int Buildings { get; init; } = 65;
    public int Slope { get; init; } = 70;

    public void Validate()
    {
        if (Version != 1)
            throw new ArgumentException($"Version de ville inconnue {Version}.");
        Range(Side, 32, 256, nameof(Side));
        Range(PlazaSide, 4, Math.Min(24, Side - 12), nameof(PlazaSide));
        Range(Streets, 0, 100, nameof(Streets));
        Range(Buildings, 0, 100, nameof(Buildings));
        Range(Slope, 0, 100, nameof(Slope));
    }

    private static void Range(int value, int min, int max, string name)
    {
        if (value < min || value > max)
            throw new ArgumentOutOfRangeException(name, value, $"Valeur attendue entre {min} et {max}.");
    }

    public static CityProfile Read(string json)
    {
        var profile = JsonSerializer.Deserialize<CityProfile>(json, ProfileJson.Options)
            ?? throw new JsonException("Profil de ville absent.");
        profile.Validate();
        return profile;
    }

    public string Write()
    {
        Validate();
        return JsonSerializer.Serialize(this, ProfileJson.Options);
    }
}
