using System;
using System.Linq;
using System.Text.Json.Serialization;
using System.Collections.Generic;

namespace MapGenerator.Core;

public readonly record struct CountRange(int Min, int Max)
{
    internal void Validate(string field, int minimum)
    {
        if (Min < minimum || Max < Min)
            throw new ArgumentException($"Expected {minimum} <= min <= max, got [{Min}, {Max}].", field);
    }
}

public sealed record WorldProfile
{
    [JsonRequired]
    public int Version { get; init; } = 1;
    public Grid Grid { get; init; } = new(512, 512);
    public ulong Seed { get; init; }
    public long MemoryBudgetBytes { get; init; } = 512L * 1024 * 1024;
    public TerrainSettings Terrain { get; init; } = new();
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? BerryBushes { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? IronVeins { get; init; }
    public int TallGrassPercent { get; init; } = 12;
    public ClimateSettings Climate { get; init; } = new();
    public HydrologySettings Hydrology { get; init; } = new();
    public BridgeSettings Bridges { get; init; } = new();
    public ConnectionSettings Connections { get; init; } = new();
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ExplorationSettings? Exploration { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CampSettings? Camps { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ProgressionSettings? Progression { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? NameLexicon { get; init; }
    public CountRange Continents { get; init; } = new(1, 1);
    public BiomeSettings BiomeSettings { get; init; } = new();
    public CountRange Biomes { get; init; } = new(2, 2);
    public CountRange Caves { get; init; } = new(0, 0);
    // Without caves all dungeons are outdoors.
    [JsonIgnore]
    public CountRange Dungeons
    {
        get => RequestedDungeons ?? new(1, 1);
        init => RequestedDungeons = value;
    }
    // A natural preview has no settlements or explicit exploration quota.
    [JsonInclude, JsonPropertyName("dungeons"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    internal CountRange? RequestedDungeons
    {
        get;
        init => field = value ?? throw new System.Text.Json.JsonException("Expected a dungeons range.");
    }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? UndergroundDungeons { get; init; }
    internal bool HasDungeonRequest => CitiesPerContinent > 0 || RequestedDungeons != null || UndergroundDungeons != null || Caves.Max > 0;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CityProfile? City { get; init; }
    public int CitiesPerContinent { get; init; }
    public CountRange Villages { get; init; } = new(1, 1);
    public Dictionary<int, CountRange> VillageOverrides { get; init; } = new();

    public CountRange VillagesFor(int continentId)
    {
        if (continentId < 1 || continentId > Continents.Max)
            throw new ArgumentOutOfRangeException(nameof(continentId));
        return VillageOverrides.GetValueOrDefault(continentId, Villages);
    }

    public void Validate()
    {
        if (Version != 1)
            throw new ArgumentException($"Unsupported profile version {Version}.");
        ArgumentNullException.ThrowIfNull(Grid);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MemoryBudgetBytes);
        ArgumentNullException.ThrowIfNull(VillageOverrides);
        ArgumentNullException.ThrowIfNull(Terrain);
        Terrain.Validate();
        ArgumentNullException.ThrowIfNull(Hydrology);
        Hydrology.Validate();
        ArgumentNullException.ThrowIfNull(Climate);
        Climate.Validate();
        if (NameLexicon != null)
        {
            if (NameLexicon.Count == 0)
                throw new ArgumentException("Expected at least one place name.", nameof(NameLexicon));
            foreach (string name in NameLexicon)
                if (string.IsNullOrWhiteSpace(name) || name.Length > 40 || name.Trim() != name || name.Any(char.IsControl))
                    throw new ArgumentException("Expected a trimmed name of 1 to 40 characters without controls.", nameof(NameLexicon));
        }
        if (BerryBushes < 0)
            throw new ArgumentOutOfRangeException(nameof(BerryBushes));
        if (IronVeins < 0)
            throw new ArgumentOutOfRangeException(nameof(IronVeins));
        if (TallGrassPercent is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(TallGrassPercent));
        Continents.Validate(nameof(Continents), 1);
        ArgumentNullException.ThrowIfNull(Connections);
        ArgumentNullException.ThrowIfNull(Bridges);
        Bridges.Validate();
        Connections.Resolve(Continents.Min);
        Progression?.Validate(Grid);
        Biomes.Validate(nameof(Biomes), 2);
        ArgumentNullException.ThrowIfNull(BiomeSettings);
        BiomeSettings.Validate(Biomes.Max);
        Caves.Validate(nameof(Caves), 0);
        Dungeons.Validate(nameof(Dungeons), 1);
        if (UndergroundDungeons < 0 || UndergroundDungeons > Dungeons.Max)
            throw new ArgumentOutOfRangeException(nameof(UndergroundDungeons));
        if (UndergroundDungeons > 0 && Caves.Max == 0)
            throw new ArgumentException("Donjons souterrains impossibles sans grotte.", nameof(UndergroundDungeons));
        if (CitiesPerContinent is < 0 or > 12)
            throw new ArgumentOutOfRangeException(nameof(CitiesPerContinent));
        Exploration?.Validate();
        Camps?.Validate(CitiesPerContinent);
        City?.Validate();
        Villages.Validate(nameof(Villages), 0);
        foreach (int id in VillageOverrides.Keys)
            VillagesFor(id).Validate($"VillageOverrides[{id}]", 0);
    }
}
