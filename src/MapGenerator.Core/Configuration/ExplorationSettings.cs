using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MapGenerator.Core;

public readonly record struct RuinOrigin([property: JsonRequired] int X, [property: JsonRequired] int Y);

public sealed record ExplorationSettings([property: JsonRequired] int Version, int Ruins = 0, int Monuments = 0,
    int MinimumCityGapTiles = 12, IReadOnlyList<RuinOrigin>? FixedRuins = null)
{
    [JsonIgnore]
    public bool Active => Ruins > 0 || Monuments > 0;

    public static ExplorationSettings Read(string json) =>
        JsonSerializer.Deserialize<ExplorationSettings>(json, ProfileJson.Options) ?? throw new JsonException("Exploration absente.");

    internal void Validate()
    {
        if (Version != 1)
            throw new ArgumentException($"Exploration · Version {Version} inconnue.");
        if (Ruins < 0 || Monuments < 0 || MinimumCityGapTiles < 1)
            throw new ArgumentException("Exploration · Quota négatif ou distance inférieure à une tuile.");
        if (FixedRuins?.Count > Ruins)
            throw new ArgumentException("Exploration · Le nombre de ruines imposées dépasse le quota.");
    }
}
