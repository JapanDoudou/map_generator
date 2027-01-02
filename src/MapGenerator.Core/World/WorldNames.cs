using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;

namespace MapGenerator.Core;

public sealed class WorldNames
{
    private static readonly string[] Roots = ["Aube", "Bel", "Brume", "Clair", "Cor", "Douce", "Fauve", "Fleur",
        "Haut", "Lune", "Mir", "Mont", "Or", "Roche", "Sol", "Val"];
    private static readonly string[] Endings = ["bois", "brise", "combe", "cour", "crête", "feuille", "font", "garde",
        "lac", "lande", "lys", "mer", "mont", "pierre", "rive", "vent"];

    public IReadOnlyDictionary<int, string> Territories { get; }
    public IReadOnlyDictionary<string, string> Places { get; }
    internal static WorldNames Empty { get; } = new([], new(StringComparer.Ordinal));

    private WorldNames(Dictionary<int, string> territories, Dictionary<string, string> places)
    {
        Territories = new ReadOnlyDictionary<int, string>(territories);
        Places = new ReadOnlyDictionary<string, string>(places);
    }

    // Sort only logical destinations before vegetation. Names never participate in placement.
    internal static WorldNames Assign(WorldProfile profile, TerritoryMap map, EntityStore entities,
        NaturalNetwork network, CancellationToken token)
    {
        var territories = new Dictionary<int, string>();
        var places = new Dictionary<string, string>(StringComparer.Ordinal);
        var global = new NamePool();
        foreach (int id in map.Items.Keys.Order())
        {
            token.ThrowIfCancellationRequested();
            string name = Draw(new(profile.Seed, "names.v1.territory", (ulong)id), profile.NameLexicon);
            territories.Add(id, global.Claim(name));
        }
        var local = new Dictionary<int, NamePool>();
        var destinations = entities.Items.Where(e => e.Model.Key is "city" or "village" or "hotel" or "grocer" or "smith");
        foreach (var place in destinations.OrderBy(e => e.Id, StringComparer.Ordinal))
            Name(place.Id, place.X, place.Y);
        foreach (var dungeon in network.Dungeons)
            Name(dungeon.Id, dungeon.Entrance.X, dungeon.Entrance.Y);
        foreach (var camp in network.Camps)
            Name(camp.Id, camp.Entrance.X, camp.Entrance.Y);
        foreach (var site in network.Landmarks)
            Name(site.Id, site.Entrance.X, site.Entrance.Y);
        return new(territories, places);

        void Name(string key, int x, int y)
        {
            token.ThrowIfCancellationRequested();
            int id = map.IdAt(x, y);
            if (!local.TryGetValue(id, out var pool))
            {
                pool = new();
                local.Add(id, pool);
            }
            string name = Draw(new(profile.Seed, "names.v1.place." + key), profile.NameLexicon);
            places.Add(key, pool.Claim(name));
        }
    }

    private static string Draw(RandomStream random, IReadOnlyList<string>? lexicon)
    {
        if (lexicon != null)
            return lexicon[(int)(random.Next() % (uint)lexicon.Count)];
        return Roots[random.Next() % (uint)Roots.Length] + Endings[random.Next() % (uint)Endings.Length];
    }

    // A previous suffix may itself be a lexicon entry. Each candidate is checked before use.
    private sealed class NamePool
    {
        private readonly Dictionary<string, int> next = new(StringComparer.OrdinalIgnoreCase);

        internal string Claim(string name)
        {
            if (next.TryAdd(name, 2))
                return name;
            int number = next[name];
            string candidate;
            do
            {
                candidate = FormattableString.Invariant($"{name} {number}");
                number++;
            } while (!next.TryAdd(candidate, 2));
            next[name] = number;
            return candidate;
        }
    }
}
