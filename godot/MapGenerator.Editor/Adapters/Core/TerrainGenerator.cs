using System.Threading;
using System.Collections.Generic;
using System.Linq;
using MapGenerator.Core;
using MapGenerator.Editor.Generation;

namespace MapGenerator.Editor.Adapters.Core;

public sealed class TerrainGenerator : IMapGenerator
{
    public MapFrame Generate(MapRequest request, CancellationToken token)
    {
        var profile = new WorldProfile
        {
            Grid = request.MetersPerTile is double scale
                ? new(request.Side, request.Side, metersPerTile: scale)
                : new(request.Side, request.Side),
            Seed = request.Seed,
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
        var terrain = NaturalTerrain.Generate(profile, token: token);
        var map = terrain.Relief;
        var downstream = new int[profile.Grid.Count];
        var discharge = new long[profile.Grid.Count];
        var widths = new sbyte[profile.Grid.Count];
        var currents = new CurrentReading[profile.Grid.Count];
        var sources = new bool[profile.Grid.Count];
        string?[] names = [null, "Toundra", "Taïga", "Prairie", "Désert", "Forêt tempérée", "Savane", "Forêt tropicale"];
        var readings = new ClimateReading[profile.Grid.Count];
        var heights = new short[profile.Grid.Count];
        var regions = new int[profile.Grid.Count];
        for (int y = 0; y < request.Side; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < request.Side; x++)
            {
                int i = y * request.Side + x;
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
        var views = TerrainPalette.RenderClimate(terrain, token);
        return new(request, colors, heights, regions)
        {
            Network = RenderNetwork(terrain, colors, token),
            ConnectionSummary = Describe(terrain.Connections, map.Land.Count),
            Downstream = downstream,
            Discharge = discharge,
            Sources = sources,
            Views = new(views.Temperature, views.Humidity, views.Forest, TerrainPalette.RenderBiomes(terrain, token), terrain.Biomes.Count),
            Climate = readings,
            Currents = currents,
            ChannelWidths = widths
        };
    }

    private static NetworkView RenderNetwork(NaturalTerrain terrain, byte[] colors, CancellationToken token)
    {
        var labels = new Dictionary<int, string>();
        var grid = terrain.Relief.Elevation.Grid;
        foreach (var bridge in terrain.Bridges)
        {
            string label = $"Pont {bridge.First}–{bridge.Second}";
            foreach (var point in bridge.Axis)
                labels.Add(point.Y * grid.Width + point.X, label);
        }
        return new(NetworkPalette.Render(terrain, colors, token), terrain.Bridges.Count, labels);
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
