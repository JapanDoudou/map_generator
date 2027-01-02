using System;
using System.Collections.Generic;
using System.Threading;

namespace MapGenerator.Core;

public enum LandmarkKind { Ruin, Monument }

public sealed record LandmarkSite(string Id, LandmarkKind Kind, TileArea Area)
{
    public RoadPoint Entrance => new(Area.X + Area.Width / 2, Area.Bottom - 1);
    public RoadPoint Approach => new(Entrance.X, Area.Bottom);
}

internal static class LandmarkPlanner
{
    private const int RuinSide = 7;
    private const int MonumentSide = 3;

    internal static IReadOnlyList<LandmarkSite> Reserve(WorldProfile profile, NaturalTerrain terrain, Layer<int> dry,
        IReadOnlyList<Settlement> towns, CancellationToken token)
    {
        if (profile.Exploration is not { Active: true } settings)
            return [];
        long tiles = (long)RuinSide * RuinSide * settings.Ruins + (long)MonumentSide * MonumentSide * settings.Monuments;
        if (tiles > dry.Grid.Count)
            throw new ArgumentException($"Exploration · {settings.Ruins} ruines et {settings.Monuments} monuments dépassent la grille.");
        var sites = new ExplorationSites(terrain, dry);
        var result = new List<LandmarkSite>();
        foreach (var point in settings.FixedRuins ?? [])
        {
            token.ThrowIfCancellationRequested();
            var area = new TileArea(point.X, point.Y, RuinSide, RuinSide);
            string? conflict = sites.ReserveAt(area, Remote, southAccess: true);
            if (conflict != null)
                throw new ArgumentException($"Exploration · Ruine {result.Count + 1} en ({point.X},{point.Y}), {conflict}.");
            Add(LandmarkKind.Ruin, area, result.Count + 1);
        }
        Complete(LandmarkKind.Ruin, RuinSide, result.Count, settings.Ruins, "ruins.v1");
        Complete(LandmarkKind.Monument, MonumentSide, 0, settings.Monuments, "monuments.v1");
        return result.AsReadOnly();

        bool Remote(TileArea area)
        {
            foreach (var town in towns)
                if (!SiteRanking.Compatible(area, town.Area, settings.MinimumCityGapTiles))
                    return false;
            return true;
        }

        void Add(LandmarkKind kind, TileArea area, int number)
        {
            string prefix = kind == LandmarkKind.Ruin ? "ruin" : "monument";
            var site = new LandmarkSite(FormattableString.Invariant($"{prefix}-{number}"), kind, area);
            dry[site.Approach.X, site.Approach.Y] = ExplorationSites.Reserved;
            result.Add(site);
        }

        void Complete(LandmarkKind kind, int side, int count, int quota, string stream)
        {
            if (count == quota)
                return;
            foreach (var area in sites.Reserve(side, new(profile.Seed, stream), token, Remote, southAccess: true))
            {
                Add(kind, area, ++count);
                if (count == quota)
                    return;
            }
            string label = kind == LandmarkKind.Ruin ? "ruines" : "monuments";
            throw new ArgumentException($"Exploration · {count}/{quota} {label} sur sol sec à {settings.MinimumCityGapTiles} tuiles des localités.");
        }
    }
}
