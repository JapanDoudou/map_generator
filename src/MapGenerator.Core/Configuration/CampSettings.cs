using System;
using System.Text.Json;

namespace MapGenerator.Core;

public sealed record CampSettings(int Connected = 0, int Isolated = 0, int MinimumRoadDistanceTiles = 16)
{
    public static CampSettings Read(string json) =>
        JsonSerializer.Deserialize<CampSettings>(json, ProfileJson.Options) ?? throw new JsonException("Camps absents.");

    internal void Validate(int cities)
    {
        if (Connected < 0 || Isolated < 0 || MinimumRoadDistanceTiles < 2)
            throw new ArgumentException("Camps · Quotas négatifs ou distance inférieure à deux tuiles.");
        if (Connected > 0 && cities == 0)
            throw new ArgumentException("Camps · Une ville est nécessaire pour desservir un camp.");
    }
}
