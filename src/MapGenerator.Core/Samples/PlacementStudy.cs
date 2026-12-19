using System;
using System.Collections.Generic;
using System.Threading;

namespace MapGenerator.Core;

public readonly record struct SiteInspection(TileArea Area, SiteIssue Issue, Settlement? Site, int GateCount);

public sealed record PlacementSettings(int CitySize = 40, int VillageSize = 20, int Gap = 64,
    int Stride = 12, int GateWidth = 3, int Clearance = 6, int AttemptLimit = 4096,
    double MaxGrade = 5, int CityCount = 3, int VillageCount = 1,
    long IndexBudgetBytes = long.MaxValue);

public sealed class PlacementStudy
{
    private readonly SiteFilter filter;
    private readonly PlacementSettings settings;
    private readonly List<Settlement> sites = new();
    public IReadOnlyList<Settlement> Sites { get; }

    private PlacementStudy(SiteFilter filter, PlacementSettings settings)
    {
        this.filter = filter;
        this.settings = settings;
        Sites = sites.AsReadOnly();
    }

    public static PlacementStudy Build(SampleMap map, PlacementSettings? settings = null,
        CancellationToken token = default)
    {
        var config = settings ?? new();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(config.Stride);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(config.Clearance);
        ArgumentOutOfRangeException.ThrowIfLessThan(config.Gap, config.Clearance);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(config.GateWidth);
        if (!double.IsFinite(config.MaxGrade) || config.MaxGrade < 0)
            throw new ArgumentOutOfRangeException(nameof(settings));
        ArgumentOutOfRangeException.ThrowIfNegative(config.CityCount);
        ArgumentOutOfRangeException.ThrowIfNegative(config.VillageCount);
        token.ThrowIfCancellationRequested();
        var grid = map.Terrain.Grid;
        MemoryBudget.Check(Layer<byte>.RequiredBytes(grid) + 2 * Layer<int>.RequiredBytes(grid),
            config.IndexBudgetBytes);
        var filter = new SiteFilter(grid, (x, y) => Classify(map, x, y, config.MaxGrade), token);
        var study = new PlacementStudy(filter, config);
        study.Place(SettlementKind.City, config.CitySize, config.CityCount, token);
        study.Place(SettlementKind.Village, config.VillageSize, config.VillageCount, token);
        return study;
    }

    private static SiteIssue Classify(SampleMap map, int x, int y, double maxGrade)
    {
        var terrain = (Ground)map.Terrain[x, y];
        if (terrain is Ground.River or Ground.Sea)
            return SiteIssue.Water;
        if (terrain == Ground.Ridge)
            return SiteIssue.Ridge;
        var h = map.Elevation;
        double rise = maxGrade * h.Grid.MetersPerTile;
        int z = h[x, y];
        if ((x > 0 && Math.Abs(z - h[x - 1, y]) > rise) ||
            (y > 0 && Math.Abs(z - h[x, y - 1]) > rise))
            return SiteIssue.Slope;
        if ((x + 1 < h.Grid.Width && Math.Abs(z - h[x + 1, y]) > rise) ||
            (y + 1 < h.Grid.Height && Math.Abs(z - h[x, y + 1]) > rise))
            return SiteIssue.Slope;
        return SiteIssue.None;
    }

    private IReadOnlyList<Gate> Gates(TileArea area) =>
        GateFinder.Find(filter, area, settings.GateWidth, settings.Clearance);

    private bool Available(TileArea area) =>
        sites.TrueForAll(s => SiteRanking.Compatible(s.Area, area, settings.Gap));

    private IEnumerable<ScoredSite> Candidates(int size, CancellationToken token)
    {
        var grid = filter.Obstacles.Grid;
        for (long y = 0; y <= grid.Height - size; y += settings.Stride)
            for (long x = 0; x <= grid.Width - size; x += settings.Stride)
            {
                token.ThrowIfCancellationRequested();
                var area = new TileArea((int)x, (int)y, size, size);
                if (filter.Obstacles.Count(area) != 0 || !Available(area))
                    continue;
                int gates = Gates(area).Count;
                if (gates == 0)
                    continue;
                int distance = filter.Obstacles.Distance(area.X + size / 2, area.Y + size / 2);
                yield return new(area, Math.Min(distance, 512) + gates * 12);
            }
    }

    private void Place(SettlementKind kind, int size, int count, CancellationToken token)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);
        if (count == 0)
            return;
        var result = SiteSearch.Find(Candidates(size, token), count, settings.Gap, settings.AttemptLimit, token);
        if (result.Status != SearchStatus.Complete)
            throw new InvalidOperationException($"{kind}: {result.Status}, best {result.BestCount}/{count}, {result.Attempts} attempts.");
        int n = 0;
        foreach (var choice in result.Sites)
            sites.Add(new(kind, ++n, choice.Area, Gates(choice.Area), choice.Score));
    }

    public SiteInspection Inspect(int x, int y)
    {
        foreach (var site in sites)
        {
            var a = site.Area;
            if (x >= a.X && x < a.Right && y >= a.Y && y < a.Bottom)
                return new(a, SiteIssue.None, site, site.Gates.Count);
        }
        int size = settings.CitySize;
        var area = new TileArea(x - size / 2, y - size / 2, size, size);
        if (!area.Fits(filter.Obstacles.Grid))
            return new(area, SiteIssue.Outside, null, 0);
        var issue = filter.At(x, y);
        if (issue == SiteIssue.None)
            issue = filter.Test(area);
        if (issue == SiteIssue.None && !Available(area))
            issue = SiteIssue.Reserved;
        int gates = issue == SiteIssue.None ? Gates(area).Count : 0;
        if (issue == SiteIssue.None && gates == 0)
            issue = SiteIssue.NoAccess;
        return new(area, issue, null, gates);
    }
}
