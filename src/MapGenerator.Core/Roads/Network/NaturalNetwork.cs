using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace MapGenerator.Core;

public sealed record NaturalNetwork(IReadOnlyList<Settlement> Sites, IReadOnlyDictionary<RoadPoint, RoadKind> Cells,
    IReadOnlySet<RoadPoint> Gates)
{
    public IReadOnlyList<LandmarkSite> Landmarks { get; private init; } = [];
    public IReadOnlyList<CampSite> Camps { get; private init; } = [];
    public int CaveCount { get; private init; }
    public IReadOnlyList<DungeonSite> Dungeons { get; private init; } = [];
    public IReadOnlyDictionary<int, CityLayout> Cities { get; private init; } = new Dictionary<int, CityLayout>();

    public static NaturalNetwork Build(WorldProfile profile, NaturalTerrain terrain, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        profile.Validate();
        if (profile.Grid != terrain.Relief.Elevation.Grid)
            throw new ArgumentException("Settlement profile and terrain grids must match.", nameof(profile));
        var cells = new Dictionary<RoadPoint, RoadKind>();
        var gates = new HashSet<RoadPoint>();
        if (!profile.HasDungeonRequest && profile.Exploration is not { Active: true } && profile.Camps is not { Isolated: > 0 })
            return new([], cells, gates);

        // Allow for masks, road costs, tile records, candidate ordering and one active A* search.
        MemoryBudget.Check(112L * profile.Grid.Count, profile.MemoryBudgetBytes);
        var dry = DryLand.Largest(terrain.Relief.Land, terrain.Rivers.Footprint, token);
        var sites = profile.CitiesPerContinent == 0 ? [] : NaturalSites.Place(profile, terrain, dry, token);
        foreach (var site in sites)
            for (int y = site.Area.Y; y < site.Area.Bottom; y++)
                for (int x = site.Area.X; x < site.Area.Right; x++)
                    dry[x, y] = ExplorationSites.Reserved;
        var (caves, dungeons) = profile.HasDungeonRequest
            ? DungeonPlanner.Reserve(profile, terrain, dry, token)
            : (0, Array.Empty<DungeonSite>());
        var camps = CampPlanner.Reserve(profile, terrain, dry, token);
        var landmarks = LandmarkPlanner.Reserve(profile, terrain, dry, sites, token);
        var cities = new Dictionary<int, CityLayout>();
        if (sites.Count == 0)
            return Finish();
        var roads = new RoadGrid(profile.Grid, Sample, token: token)
        { Frontiers = terrain.Progression == null ? null : terrain.Frontiers };
        var regions = terrain.Relief.Land.Regions;
        foreach (var group in sites.GroupBy(s => regions[s.Area.X, s.Area.Y]))
        {
            token.ThrowIfCancellationRequested();
            var towns = group.Where(s => s.Kind == SettlementKind.City).Select(Entrances).ToArray();
            var access = towns.Select(t => t.Select(e => e.Access).ToArray()).ToArray();
            var pairs = PairSearch.Evaluate(roads, access, new(Threads: 1, Neighbors: 1, PreferFacing: true), token);
            var tree = Kruskal.Select(towns.Length, pairs);
            if (tree.Groups.Count > 1)
                throw Failure(group.Key);
            foreach (var pair in tree.Links)
            {
                var route = pair.Route!;
                Add(route.Path, RoadKind.Main);
                towns[pair.A].Single(e => e.Access == route.From).Connect(cells, gates, RoadKind.Main, profile.City != null);
                towns[pair.B].Single(e => e.Access == route.To).Connect(cells, gates, RoadKind.Main, profile.City != null);
            }
            var entries = towns.SelectMany(t => t).ToArray();
            foreach (var bridge in terrain.Bridges)
            {
                if (bridge.First == group.Key)
                    Join(bridge.Axis[0], entries, group.Key, RoadKind.Main);
                if (bridge.Second == group.Key)
                    Join(bridge.Axis[^1], entries, group.Key, RoadKind.Main);
            }
            foreach (var village in group.Where(s => s.Kind == SettlementKind.Village))
            {
                var approach = Entrances(village);
                var start = approach.MinBy(e => entries.Min(t => Distance(e.Access.Point, t.Access.Point)))!;
                Join(start.Access.Point, entries, group.Key, RoadKind.Track);
                start.Connect(cells, gates, RoadKind.Track);
            }
            foreach (var camp in camps)
                if (regions[camp.Entrance.X, camp.Entrance.Y] == group.Key)
                    Join(camp.Approach, entries, group.Key, RoadKind.Trail);
        }
        if (profile.City is { } city)
        {
            long tiles = (long)city.Side * city.Side * sites.Count(s => s.Kind == SettlementKind.City);
            MemoryBudget.Check(112L * profile.Grid.Count + tiles * 384, profile.MemoryBudgetBytes);
            foreach (var site in sites.Where(s => s.Kind == SettlementKind.City))
            {
                token.ThrowIfCancellationRequested();
                var used = site.Gates.Where(g => gates.Contains(new(g.X, g.Y))).ToArray();
                var layout = CityGenerator.Generate(new(city, profile.Seed, site.Number, site.Area,
                    terrain.Relief.Elevation, used), token);
                cities.Add(site.Number, layout);
                foreach (var point in layout.Streets.OrderBy(p => p.Y).ThenBy(p => p.X))
                    cells.TryAdd(point, RoadKind.Main);
            }
        }
        return Finish();

        NaturalNetwork Finish() => new(sites, cells, gates)
        {
            Cities = cities,
            CaveCount = caves,
            Dungeons = dungeons,
            Landmarks = landmarks,
            Camps = CampPlanner.Complete(profile, terrain, dry, camps, cells.Keys, token)
        };

        RoadTile Sample(int x, int y)
        {
            if (dry[x, y] <= 0)
                return new(Reserved: true);
            // Natural terrain always has an ocean border. Normalize local relief before
            // squaring its cost, so a steep dry pass remains available as a last resort.
            var elevation = terrain.Relief.Elevation;
            int height = elevation[x, y];
            int rise = Math.Abs(height - elevation[x - 1, y]) + Math.Abs(height - elevation[x, y - 1]);
            return new(Grade: rise / (rise + 200.0), Resistance: terrain.Climate.Forest[x, y] / 200.0);
        }

        void Join(RoadPoint source, TownEntrance[] ends, int id, RoadKind kind)
        {
            var end = ends.MinBy(e => Distance(source, e.Access.Point))!;
            var path = RoadSearch.Find(roads, source, end.Access.Point, token: token) ?? throw Failure(id);
            Add(path, kind);
            end.Connect(cells, gates, kind, profile.City != null);
        }

        void Add(RoadPath path, RoadKind kind)
        {
            foreach (var point in path.Axis)
                cells.TryAdd(point, kind);
        }
    }

    private static long Distance(RoadPoint a, RoadPoint b)
    {
        long dx = a.X - b.X, dy = a.Y - b.Y;
        return dx * dx + dy * dy;
    }

    private static TownEntrance[] Entrances(Settlement site) => site.Gates.Select(g => TownEntrance.From(site, g, 1)).ToArray();

    private static InvalidOperationException Failure(int id) => new($"Réseau déconnecté sur la composante sèche du continent {id}.");
}
