using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;

namespace MapGenerator.Core;

[JsonConverter(typeof(JsonStringEnumConverter<FrontierScope>))]
public enum FrontierScope { Passage, Territory }

[JsonConverter(typeof(JsonStringEnumConverter<BarrierKind>))]
public enum BarrierKind { Geographic, Event }

[JsonConverter(typeof(JsonStringEnumConverter<ObjectiveMode>))]
public enum ObjectiveMode { All, Any }

[JsonConverter(typeof(JsonStringEnumConverter<ObjectiveKind>))]
public enum ObjectiveKind { Dungeon, CityEvent }

public sealed record Objective([property: JsonRequired] ObjectiveKind Kind, string Id, string? CityId = null);

public sealed record Passage([property: JsonRequired] int FromX, [property: JsonRequired] int FromY,
    [property: JsonRequired] int ToX, [property: JsonRequired] int ToY)
{
    internal RoadPoint From => new(FromX, FromY);
    internal RoadPoint To => new(ToX, ToY);

    internal bool Matches(RoadPoint a, RoadPoint b) => (From == a && To == b) || (From == b && To == a);
}

public sealed record FrontierRule(string Id, int Source, int Target, [property: JsonRequired] FrontierScope Scope,
    [property: JsonRequired] BarrierKind Barrier, [property: JsonRequired] ObjectiveMode Mode,
    IReadOnlyList<Objective> Objectives, Passage? Passage = null)
{
    // Crossing endpoints are in traversal order. A territory rule includes third-party entrances.
    public bool Covers(int from, int to, RoadPoint a, RoadPoint b)
    {
        if (from == to)
            return false;
        if (Scope == FrontierScope.Territory)
            return from == Target || to == Target;
        if (Passage == null)
            return false;
        if (from == Source && to == Target)
            return Passage.From == a && Passage.To == b;
        return from == Target && to == Source && Passage.To == a && Passage.From == b;
    }

    internal void Validate(Grid grid)
    {
        if (Source <= 0 || Target <= 0 || Source == Target)
            throw Invalid("territoires invalides");
        if (!Enum.IsDefined(Scope) || !Enum.IsDefined(Barrier) || !Enum.IsDefined(Mode))
            throw Invalid("type inconnu");
        if ((Scope == FrontierScope.Passage) != (Passage != null))
            throw Invalid("portée incompatible avec le passage");
        if (Passage != null && (!Inside(Passage.From) || !Inside(Passage.To)))
            throw Invalid("passage hors carte");
        if (Objectives == null || Objectives.Count == 0)
            throw Invalid("objectif manquant");
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var objective in Objectives)
        {
            if (objective == null || !Enum.IsDefined(objective.Kind))
                throw Invalid("objectif inconnu");
            if (string.IsNullOrWhiteSpace(objective.Id) || !ids.Add(objective.Id))
                throw Invalid("objectif vide ou en double");
            if (objective.CityId != null && (objective.Kind != ObjectiveKind.CityEvent || string.IsNullOrWhiteSpace(objective.CityId)))
                throw Invalid("ville incompatible avec l’objectif");
        }

        bool Inside(RoadPoint p) => (uint)p.X < grid.Width && (uint)p.Y < grid.Height;
    }

    internal ArgumentException Invalid(string reason) => new($"Progression · {Id} · {reason}.");
}

public sealed record ProgressionSettings([property: JsonRequired] int Version, int StartTerritory, IReadOnlyList<FrontierRule> Rules)
{
    public static ProgressionSettings Read(string json) =>
        JsonSerializer.Deserialize<ProgressionSettings>(json, ProfileJson.Options) ?? throw new JsonException("Progression absente.");

    internal void Validate(Grid grid)
    {
        if (Version != 1)
            throw new ArgumentException($"Progression · version {Version} inconnue.");
        if (StartTerritory <= 0 || Rules == null)
            throw new ArgumentException("Progression · départ ou règles absents.");
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var targets = new HashSet<int>();
        var passages = new HashSet<(RoadPoint, RoadPoint)>();
        foreach (var rule in Rules)
        {
            if (rule == null || string.IsNullOrWhiteSpace(rule.Id) || !ids.Add(rule.Id))
                throw new ArgumentException("Progression · frontière vide ou en double.");
            rule.Validate(grid);
            if (rule.Passage is { } p)
            {
                if (!passages.Add((p.From, p.To)) || passages.Contains((p.To, p.From)))
                    throw rule.Invalid("passage en double");
            }
            else if (!targets.Add(rule.Target) || rule.Target == StartTerritory)
                throw rule.Invalid("territoire déjà protégé ou départ verrouillé");
        }
    }

    internal void CheckTerrain(NaturalTerrain terrain, CancellationToken token)
    {
        var territories = terrain.Territories;
        var land = terrain.Relief.Land.Regions;
        if (!territories.Items.ContainsKey(StartTerritory))
            throw new ArgumentException($"Progression · départ {StartTerritory} absent.");
        foreach (var rule in Rules)
        {
            token.ThrowIfCancellationRequested();
            if (!territories.Items.TryGetValue(rule.Source, out var source) || !territories.Items.ContainsKey(rule.Target))
                throw rule.Invalid($"territoire absent {rule.Source} ou {rule.Target}");
            int first = Continent(rule.Source), second = Continent(rule.Target);
            if (first != second && terrain.Connections[first, second] == ConnectionRule.Forbidden)
                throw rule.Invalid($"pont {first}–{second} interdit");
            if (rule.Passage is { } p && (Owner(p.From) != rule.Source || Owner(p.To) != rule.Target))
                throw rule.Invalid("extrémités hors des territoires indiqués");
            if (first == second)
            {
                if (!source.Neighbors.Contains(rule.Target))
                    throw rule.Invalid("territoires non voisins");
                if (rule.Passage is { } gate && Math.Abs(gate.FromX - gate.ToX) + Math.Abs(gate.FromY - gate.ToY) != 1)
                    throw rule.Invalid("passage non cardinal");
            }
            else if (!terrain.Bridges.Any(bridge => Connects(rule, bridge)))
                throw rule.Invalid($"pont {first}–{second} absent entre ces territoires");
        }

        int Continent(int id) => land[(id - 1) % land.Grid.Width, (id - 1) / land.Grid.Width];

        int? Owner(RoadPoint point) => territories[point.X, point.Y]?.Id;

        bool Connects(FrontierRule rule, CoastalBridge bridge)
        {
            var a = bridge.Axis[0];
            var b = bridge.Axis[^1];
            if (rule.Passage != null)
                return rule.Passage.Matches(a, b);
            int? first = Owner(a), second = Owner(b);
            return (first == rule.Source && second == rule.Target) || (first == rule.Target && second == rule.Source);
        }
    }
}
