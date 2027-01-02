using System;
using System.IO;
using System.Threading;
using System.Text.Json;
using System.Collections.Generic;
using System.Linq;
using MapGenerator.Core;
using MapGenerator.Editor.Generation;

namespace MapGenerator.Editor.Adapters.Core;

public sealed class TerrainGenerator : ILiveMapGenerator
{
    public string FirstStage => GenerationPipeline.FirstStage;

    public MapFrame Generate(MapRequest request, CancellationToken token) => GenerateFrame(request, null, token);

    public MapFrame GenerateLive(MapRequest request, PreviewObserver observer, CancellationToken token) =>
        GenerateFrame(request, (stage, pixels) => observer(new(stage.Index, stage.Total, stage.Name, stage.NextName,
            stage.Percent, stage.Duration, stage.Elapsed, stage.Width, stage.Height), pixels), token);

    private static MapFrame GenerateFrame(MapRequest request, StageObserver? observer, CancellationToken token)
    {
        var profile = new WorldProfile
        {
            Grid = request.MetersPerTile is double scale
                ? new(request.Side, request.Side, metersPerTile: scale)
                : new(request.Side, request.Side),
            Seed = request.Seed,
            Progression = ReadSettings(request.ProgressionFile, "Progression", ProgressionSettings.Read),
            Exploration = ReadSettings(request.ExplorationFile, "Exploration", ExplorationSettings.Read),
            Camps = ReadSettings(request.CampFile, "Camps", CampSettings.Read),
            Climate = request.Climate is { } climate ? new((ClimateModel)climate.Model,
                climate.Heat,
                climate.Moisture,
                climate.Forest,
                climate.WaterReachTiles,
                climate.LapseRate,
                climate.WarpPercent,
                climate.EquatorPercent,
                climate.BeltPercent,
                climate.PolarC,
                climate.EquatorAridity,
                climate.Regions,
                climate.RegionSpread,
                climate.Transition,
                climate.Diversity,
                (WindDirection)climate.Wind,
                climate.WindStrength,
                climate.Evaporation,
                climate.MountainEffect,
                climate.TransportTiles,
                climate.LatitudeInfluence) : new(),
            Hydrology = request.Water is { } water
                ? new(water.MinimumBasinTiles, water.MinimumHeightMeters, water.Rainfall,
                    water.RiverDischarge, water.MaximumWidthTiles, water.BedDepthMeters, water.MeanderPercent,
                    water.GradeDistanceTiles, water.RapidsPercent, water.WaterfallPercent)
                : new(),
            Bridges = request.Bridges is { } bridge ? new(bridge.MaximumSpanTiles, bridge.MaximumRiseMeters) : new(),
            Continents = new(request.Continents, request.Continents),
            Terrain = new(request.MinimumArea, request.SeaGap, MinimumMeters: request.MinimumMeters,
                MaximumMeters: request.MaximumMeters, CoastRoughness: request.CoastRoughness, MountainStrength: request.MountainStrength)
        };
        if (request.Biomes is { } biomes)
            profile = profile with
            {
                Biomes = new(biomes.Count, biomes.Count),
                BiomeSettings = new(biomes.MinimumAreaTiles, biomes.Regions, biomes.SmoothingPasses)
            };
        if (request.Connections is { } connections)
            profile = profile with
            {
                Connections = new()
                {
                    Preset = (ConnectionPreset)connections.Preset,
                    Pairs = connections.Pairs.Select(p => new ConnectionPair(p.First, p.Second, (ConnectionRule)p.Rule)).ToArray()
                }
            };
        if (request.Settlements is { } settlements)
            profile = profile with
            {
                CitiesPerContinent = settlements.Cities,
                City = settlements.CityJson == null ? null : CityProfile.Read(settlements.CityJson),
                Villages = new(settlements.Villages, settlements.Villages)
            };
        var world = GenerationPipeline.Run(profile, observer, token: token);
        var (terrain, network, entities) = world;
        var worldNames = world.Names;
        var map = terrain.Relief;
        var downstream = new int[profile.Grid.Count];
        var discharge = new long[profile.Grid.Count];
        var widths = new sbyte[profile.Grid.Count];
        var currents = new CurrentReading[profile.Grid.Count];
        var sources = new bool[profile.Grid.Count];
        string?[] names = [null, "Toundra", "Taïga", "Prairie", "Désert", "Forêt tempérée", "Savane", "Forêt tropicale"];
        var labels = new Dictionary<int, string>();
        var readings = new ClimateReading[profile.Grid.Count];
        var heights = new short[profile.Grid.Count];
        var regions = new int[profile.Grid.Count];
        for (int y = 0; y < request.Side; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < request.Side; x++)
            {
                int i = y * request.Side + x;
                string? feature = terrain.Coast[x, y] switch
                {
                    CoastKind.Landing => "Plage · Débarquement",
                    CoastKind.Beach => "Plage sans sortie",
                    CoastKind.Cliff => "Falaise",
                    _ when terrain.Wetlands[x, y] == WetlandKind.Marsh => "Marais",
                    _ when terrain.Wetlands[x, y] == WetlandKind.Floodplain => "Zone inondable",
                    _ => null
                };
                if (feature != null)
                    labels.Add(i, feature);
                readings[i] = new(terrain.Climate.TemperatureC[x, y], terrain.Climate.Humidity[x, y], terrain.Climate.Forest[x, y],
                    terrain.Rivers.Footprint[x, y] == 0 ? names[terrain.Biomes.Types[x, y]] : null, terrain.Biomes.Regions[x, y]);
                discharge[i] = terrain.Runoff.Discharge[x, y];
                widths[i] = (sbyte)terrain.Rivers.Width[x, y];
                if (widths[i] == 0)
                    widths[i] = (sbyte)-terrain.Rivers.Footprint[x, y];
                if (widths[i] > 0)
                {
                    string label = terrain.Currents.Kind[x, y] switch
                    {
                        RiverCurrents.Rapids => "Rapides",
                        RiverCurrents.Waterfall => "Cascade",
                        _ => "Eau calme"
                    };
                    currents[i] = new((float)terrain.Currents.GradePercent[x, y], label);
                }
                sources[i] = terrain.Runoff.Sources[x, y] != 0;
                heights[i] = map.Elevation[x, y];
                regions[i] = map.Land.Regions[x, y];
                downstream[i] = terrain.Water.IsLake(x, y) ? MapFrame.Lake : terrain.Downstream[x, y];
            }
        }
        var colors = TerrainPalette.RenderNatural(terrain, profile.Terrain, token);
        var views = TerrainPalette.RenderClimate(terrain, profile.Seed, token);
        var territories = terrain.Territories;
        var progression = terrain.Progression;
        return new(request, colors, heights, regions)
        {
            Entities = new TreeSession(entities, colors, request, progression, profile.Camps, profile.Exploration, worldNames).Open(token),
            Network = RenderNetwork(terrain, network, colors, labels, worldNames, token),
            ConnectionSummary = Describe(terrain.Connections, map.Land.Count),
            Downstream = downstream,
            Discharge = discharge,
            Sources = sources,
            Views = new(views.Temperature, views.Humidity, views.Forest, TerrainPalette.RenderBiomes(terrain, token), terrain.Biomes.Count)
            {
                TerritoryCount = territories.Items.Count,
                InspectTerritory = (x, y) => DescribeTerritory(territories[x, y], worldNames, progression, x, y)
            },
            Climate = readings,
            Currents = currents,
            ChannelWidths = widths
        };
    }

    private static T? ReadSettings<T>(string? file, string label, Func<string, T> read) where T : class
    {
        if (file == null)
            return null;
        try
        {
            return read(File.ReadAllText(file));
        }
        catch (JsonException error)
        {
            throw new ArgumentException($"{label} · JSON invalide à {error.Path}.", error);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            throw new ArgumentException($"{label} · Fichier illisible · {Path.GetFileName(file)}.", error);
        }
    }

    private static string? DescribeTerritory(Territory? territory, WorldNames names, ProgressionSettings? progression, int x, int y)
    {
        if (territory == null)
            return null;
        string text = $"Territoire {territory.Id} « {names.Territories[territory.Id]} »  ·  Difficulté {territory.Difficulty}/3  ·  Voisins {territory.Neighbors.Count}";
        if (progression?.StartTerritory == territory.Id)
            text += "  ·  Départ";
        if (progression == null)
            return text + "  ·  Sans prérequis";
        int count = 0;
        foreach (var rule in progression.Rules)
        {
            if (rule.Target != territory.Id)
                continue;
            if (rule.Passage is { } p && (p.ToX != x || p.ToY != y))
                continue;
            if (++count <= 2)
                text += "\n" + DescribeRule(rule);
        }
        if (count == 0)
            return text + "  ·  Sans prérequis";
        return count > 2 ? text + $"  ·  +{count - 2} règle(s)" : text;
    }

    private static string DescribeRule(FrontierRule rule)
    {
        string scope = rule.Scope == FrontierScope.Passage ? "Passage" : "Territoire protégé";
        string type = rule.Barrier == BarrierKind.Event ? "Événement" : "Géographie";
        string separator = rule.Mode == ObjectiveMode.All ? " ET " : " OU ";
        string goals = string.Join(separator, rule.Objectives.Take(2).Select(DescribeObjective));
        if (rule.Objectives.Count > 2)
            goals += $"  ·  +{rule.Objectives.Count - 2} objectif(s)";
        return $"{scope} · {ShortLabel(rule.Id)} · {type} · {goals}";
    }

    private static string DescribeObjective(Objective objective) => objective.CityId == null
        ? ShortLabel(objective.Id)
        : $"{ShortLabel(objective.Id)} ({ShortLabel(objective.CityId)})";

    private static string ShortLabel(string label) => label.Length > 16 ? label[..15] + "…" : label;

    internal static EntityView RenderEntities(EntityStore store, byte[] colors, WorldNames names, CancellationToken token)
    {
        // The worker transfers the completed store. No further writes after publication.
        var anchors = store.Items.Where(item => item.Model.Key == "house")
            .OrderBy(item => item.Id.Length).ThenBy(item => item.Id, System.StringComparer.Ordinal)
            .Select(item => item.Y * store.Grid.Width + item.X).ToArray();
        return new(EntityPalette.Render(store, colors, token), store.Items.Count, anchors, Inspect);

        string? Inspect(int index)
        {
            int x = index % store.Grid.Width, y = index / store.Grid.Width;
            if (store.HasTallGrass(x, y))
                return $"Hautes herbes · ({x}, {y})";
            var items = store.At(x, y);
            if (items.Count == 0)
                return null;
            return string.Join("\n", items.Select(item =>
            {
                string kind = item.Model.Key switch
                {
                    "berry" => "Baies",
                    "iron" => "Filon de fer",
                    "rock" => "Rocher",
                    "outcrop" => "Formation rocheuse",
                    "oak" => "Chêne",
                    "pine" => "Pin",
                    "palm" => "Palmier",
                    "city" => "Ville",
                    "village" => "Village",
                    _ => CityAdapter.PlaceName(item.Model.Key)
                };
                if (item.Model.IsTree || item.Model.IsRock)
                {
                    string flat = store.TreeBlocks2D(x, y) || store.RockBlocks2D(x, y) ? "bloquée" : "libre";
                    string ground = store.TreeBlocks3D(x, y) || store.RockBlocks3D(x, y) ? "bloquée" : "libre";
                    return $"{kind} · {item.Id} · 2D {flat} · 3D {ground}";
                }
                string label = names.Places.TryGetValue(item.Id, out string? name) ? $"{item.Id} « {name} »" : item.Id;
                return $"{kind} · {label} · {item.Area.Width} × {item.Area.Height} · Ancre ({item.X}, {item.Y})";
            }));
        }
    }

    private static NetworkView RenderNetwork(NaturalTerrain terrain, NaturalNetwork network, byte[] colors,
        Dictionary<int, string> labels, WorldNames names, CancellationToken token)
    {
        var grid = terrain.Relief.Elevation.Grid;
        foreach (var (point, kind) in network.Cells)
        {
            token.ThrowIfCancellationRequested();
            labels[point.Y * grid.Width + point.X] = kind == RoadKind.Main ? "Route" : "Chemin";
        }
        foreach (var bridge in terrain.Bridges)
        {
            string label = $"Pont {bridge.First}–{bridge.Second}";
            foreach (var point in bridge.Axis)
                labels[point.Y * grid.Width + point.X] = label;
        }
        int cities = 0;
        foreach (var site in network.Sites)
        {
            token.ThrowIfCancellationRequested();
            if (site.Kind == SettlementKind.City)
                cities++;
            string name = site.Kind == SettlementKind.City ? $"Ville {site.Number}" : $"Village {site.Number}";
            name += $" « {names.Places[site.Id]} »";
            for (int y = site.Area.Y; y < site.Area.Bottom; y++)
                for (int x = site.Area.X; x < site.Area.Right; x++)
                    labels[y * grid.Width + x] = network.Gates.Contains(new(x, y)) ? $"{name} · Porte" : name;
        }
        foreach (var dungeon in network.Dungeons)
        {
            token.ThrowIfCancellationRequested();
            var area = dungeon.Area;
            string type = dungeon.CaveNumber is int cave ? $"Donjon souterrain · Grotte {cave}" : "Donjon extérieur";
            string name = $"{type} · {dungeon.Id} « {names.Places[dungeon.Id]} »";
            Label(area, dungeon.Entrance, name);
        }
        foreach (var camp in network.Camps)
        {
            token.ThrowIfCancellationRequested();
            string type = camp.Connected ? "Camp desservi" : "Camp isolé";
            Label(camp.Area, camp.Entrance, $"{type} · {camp.Id} « {names.Places[camp.Id]} »");
        }

        int ruins = 0;
        foreach (var site in network.Landmarks)
        {
            token.ThrowIfCancellationRequested();
            if (site.Kind == LandmarkKind.Ruin)
                ruins++;
            string type = site.Kind == LandmarkKind.Ruin ? "Ruine" : "Monument";
            Label(site.Area, site.Entrance, $"{type} · {site.Id} « {names.Places[site.Id]} »");
        }

        void Label(TileArea area, RoadPoint entrance, string name)
        {
            for (int y = area.Y; y < area.Bottom; y++)
                for (int x = area.X; x < area.Right; x++)
                    labels[y * grid.Width + x] = entrance == new RoadPoint(x, y) ? name + " · Entrée" : name;
        }
        var pixels = NetworkPalette.Render(terrain, colors, network, token);
        foreach (var gate in terrain.Frontiers.Crossings)
        {
            token.ThrowIfCancellationRequested();
            string feature = "Franchissement · " + string.Join(" + ", gate.Rules.Select(r => ShortLabel(r.Id)));
            labels[gate.A.Y * grid.Width + gate.A.X] = feature;
            labels[gate.B.Y * grid.Width + gate.B.X] = feature;
        }
        return new(pixels, terrain.Bridges.Count, cities, network.Sites.Count - cities, labels)
        {
            CrossingCount = terrain.Frontiers.Crossings.Count,
            DungeonCount = network.Dungeons.Count,
            CampCount = network.Camps.Count,
            RuinCount = ruins,
            MonumentCount = network.Landmarks.Count - ruins
        };
    }

    private static string Describe(ConnectionPlan plan, int count)
    {
        var required = new List<string>();
        var allowed = new List<string>();
        for (int first = 1; first < count; first++)
            for (int second = first + 1; second <= count; second++)
            {
                var rule = plan[first, second];
                if (rule != ConnectionRule.Forbidden)
                    (rule == ConnectionRule.Required ? required : allowed).Add($"{first}–{second}");
            }
        var lines = new List<string>();
        if (required.Count > 0)
            lines.Add("Imposées · " + string.Join(", ", required));
        if (allowed.Count > 0)
            lines.Add("Autorisées · " + string.Join(", ", allowed));
        return lines.Count == 0 ? "Aucune liaison" : string.Join("\n", lines);
    }
}
