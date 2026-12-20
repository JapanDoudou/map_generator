using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace MapGenerator.Core;

[JsonConverter(typeof(JsonStringEnumConverter<ConnectionPreset>))]
public enum ConnectionPreset { Isolated, Partial, Connected }

[JsonConverter(typeof(JsonStringEnumConverter<ConnectionRule>))]
public enum ConnectionRule { Forbidden, Allowed, Required }

public readonly record struct ConnectionPair(int First, int Second, [property: JsonRequired] ConnectionRule Rule);

public sealed record ConnectionSettings
{
    public ConnectionPreset Preset { get; init; }
    public IReadOnlyList<ConnectionPair> Pairs { get; init; } = [];

    public ConnectionPlan Resolve(int count) => new(this, count);
}

// Store only explicit exceptions. Even a complete graph needs no quadratic allocation.
public sealed class ConnectionPlan
{
    private readonly Dictionary<(int, int), ConnectionRule> overrides = new();
    private readonly ConnectionPreset preset;
    private readonly int count;
    internal int Count => count;
    internal bool IsEmpty => preset == ConnectionPreset.Isolated && overrides.Count == 0;

    internal ConnectionPlan(ConnectionSettings connections, int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);
        ArgumentNullException.ThrowIfNull(connections.Pairs);
        this.count = count;
        preset = connections.Preset;
        if (!Enum.IsDefined(preset))
            throw new ArgumentException("Préréglage de connexion inconnu.", nameof(connections));
        foreach (var pair in connections.Pairs)
        {
            var (first, second) = Order(pair.First, pair.Second);
            if (!Enum.IsDefined(pair.Rule))
                throw new ArgumentException($"Règle inconnue pour {first}–{second}.", nameof(connections));
            if (IsIsolated(second) && pair.Rule != ConnectionRule.Forbidden)
                throw new ArgumentException($"Liaison {first}–{second} impossible, continent {second} isolé.", nameof(connections));
            if (!overrides.TryAdd((first, second), pair.Rule))
                throw new ArgumentException($"Liaison {first}–{second} définie deux fois.", nameof(connections));
        }
    }

    private bool IsIsolated(int second) => preset == ConnectionPreset.Partial && second == count;

    private (int, int) Order(int a, int b)
    {
        int first = Math.Min(a, b), second = Math.Max(a, b);
        if (first < 1 || second > count || first == second)
            throw new ArgumentException($"Paire {first}–{second} invalide pour {count} continents.");
        return (first, second);
    }

    public ConnectionRule this[int a, int b]
    {
        get
        {
            var (first, second) = Order(a, b);
            if (overrides.TryGetValue((first, second), out var rule))
                return rule;
            if (preset == ConnectionPreset.Isolated || IsIsolated(second))
                return ConnectionRule.Forbidden;
            if (preset == ConnectionPreset.Connected && second == first + 1)
                return ConnectionRule.Required;
            return ConnectionRule.Allowed;
        }
    }
}
