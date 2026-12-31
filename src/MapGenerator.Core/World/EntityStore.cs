using System;
using System.Collections.Generic;

namespace MapGenerator.Core;

public sealed record EntityModel
{
    public bool IsRock => Key is "rock" or "outcrop";
    public bool IsTree => Key is "oak" or "pine" or "palm";
    public string Key { get; }
    public int Width { get; }
    public int Height { get; }
    public int AnchorX { get; }
    public int AnchorY { get; }

    public EntityModel(string key, int width, int height, int anchorX, int anchorY)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        if ((uint)anchorX >= width)
            throw new ArgumentOutOfRangeException(nameof(anchorX));
        if ((uint)anchorY >= height)
            throw new ArgumentOutOfRangeException(nameof(anchorY));
        Key = key;
        Width = width;
        Height = height;
        AnchorX = anchorX;
        AnchorY = anchorY;
    }
}

// X and Y locate the anchor in world tiles. Positive Y points south.
public sealed record WorldEntity(string Id, EntityModel Model, int X, int Y, Heading Orientation)
{
    public TileArea Area
    {
        get
        {
            int w = Model.Width, h = Model.Height;
            int left = Model.AnchorX, top = Model.AnchorY;
            int right = w - 1 - left, bottom = h - 1 - top;
            checked
            {
                return Orientation switch
                {
                    Heading.North => new(X - left, Y - top, w, h),
                    Heading.East => new(X - bottom, Y - left, h, w),
                    Heading.South => new(X - right, Y - bottom, w, h),
                    Heading.West => new(X - top, Y - right, h, w),
                    _ => throw new InvalidOperationException($"Unknown orientation for {Id}.")
                };
            }
        }
    }
}

// Single writer. Only occupied world tiles allocate buckets, independent of block boundaries.
public sealed class EntityStore(Grid grid)
{
    private readonly Dictionary<string, WorldEntity> entities = new(StringComparer.Ordinal);
    private readonly Dictionary<int, List<WorldEntity>> tiles = new();

    private readonly Dictionary<string, IReadOnlySet<RoadPoint>> footprints = new(StringComparer.Ordinal);

    internal IReadOnlySet<RoadPoint>? Footprint(WorldEntity entity) => footprints.GetValueOrDefault(entity.Id);

    internal void AddCity(WorldEntity city, CityLayout layout)
    {
        footprints.Add(city.Id, layout.Footprint);
        Add(city);
    }

    internal IEnumerable<RoadPoint> Roads { get; init; } = [];
    internal IEnumerable<RoadPoint> Gates { get; init; } = [];
    internal IEnumerable<CityLayout> Cities { get; init; } = [];
    internal Layer<byte>? TallGrass { get; set; }
    public bool HasGrassLayer => TallGrass != null;
    public bool HasTallGrass(int x, int y) => TallGrass?[x, y] == 1;
    public Grid Grid => grid;
    public IReadOnlyCollection<WorldEntity> Items => entities.Values;

    public IReadOnlyList<WorldEntity> At(int x, int y)
    {
        if (tiles.TryGetValue(grid.Index(x, y), out var bucket))
            return bucket.AsReadOnly();
        return Array.Empty<WorldEntity>();
    }

    // The full footprint blocks the 2D tile. Other objects have their own rules.
    public bool TreeBlocks2D(int x, int y) =>
        tiles.TryGetValue(grid.Index(x, y), out var bucket) && bucket.Exists(item => item.Model.IsTree);

    // Ground-plane disk against vertical trunks. Integers denote tile centers.
    // Scan anchor buckets only, including trunks whose crowns do not cover the query.
    public bool TreeBlocks3D(double x, double y, double radiusTiles = 0.4)
    {
        const double trunkRadiusTiles = 0.5;
        double reach = radiusTiles + trunkRadiusTiles;
        var (left, top, right, bottom) = SearchBounds(x, y, radiusTiles);
        for (int row = top; row <= bottom; row++)
            for (int column = left; column <= right; column++)
            {
                double dx = column - x, dy = row - y;
                if (dx * dx + dy * dy >= reach * reach)
                    continue;
                if (!tiles.TryGetValue(grid.Index(column, row), out var bucket))
                    continue;
                foreach (var item in bucket)
                    if (item.X == column && item.Y == row && item.Model.IsTree)
                        return true;
            }
        return false;
    }

    public bool RockBlocks2D(int x, int y) =>
        tiles.TryGetValue(grid.Index(x, y), out var bucket) && bucket.Exists(item => item.Model.IsRock);

    // Each occupied tile is a solid unit square at ground level.
    public bool RockBlocks3D(double x, double y, double radiusTiles = 0.4)
    {
        var (left, top, right, bottom) = SearchBounds(x, y, radiusTiles);
        for (int row = top; row <= bottom; row++)
            for (int column = left; column <= right; column++)
            {
                double dx = Math.Max(0, Math.Abs(column - x) - 0.5);
                double dy = Math.Max(0, Math.Abs(row - y) - 0.5);
                if (dx * dx + dy * dy < radiusTiles * radiusTiles && RockBlocks2D(column, row))
                    return true;
            }
        return false;
    }

    private (int Left, int Top, int Right, int Bottom) SearchBounds(double x, double y, double radiusTiles)
    {
        if (!double.IsFinite(x) || x < 0 || x >= grid.Width)
            throw new ArgumentOutOfRangeException(nameof(x));
        if (!double.IsFinite(y) || y < 0 || y >= grid.Height)
            throw new ArgumentOutOfRangeException(nameof(y));
        if (!double.IsFinite(radiusTiles) || radiusTiles <= 0)
            throw new ArgumentOutOfRangeException(nameof(radiusTiles));

        double reach = radiusTiles + 0.5;
        int right = (int)Math.Min(grid.Width - 1, x + reach);
        int bottom = (int)Math.Min(grid.Height - 1, y + reach);
        int left = (int)Math.Ceiling(Math.Max(0, x - reach));
        int top = (int)Math.Ceiling(Math.Max(0, y - reach));
        return (left, top, right, bottom);
    }

    public void Add(WorldEntity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        ArgumentException.ThrowIfNullOrWhiteSpace(entity.Id);
        ArgumentNullException.ThrowIfNull(entity.Model);
        grid.Index(entity.X, entity.Y);
        var area = entity.Area;
        if (!area.Fits(grid))
            throw new ArgumentOutOfRangeException(nameof(entity), $"Entity {entity.Id} exceeds the grid at {area}.");
        entities.Add(entity.Id, entity);
        foreach (int index in Indices(entity))
        {
            if (!tiles.TryGetValue(index, out var bucket))
            {
                bucket = new();
                tiles.Add(index, bucket);
            }
            bucket.Add(entity);
        }
    }

    internal bool IsTree(string id) => entities.TryGetValue(id, out var item) && item.Model.IsTree;

    internal EntityStore WithoutTrees(IReadOnlySet<string> removed, System.Threading.CancellationToken token)
    {
        var copy = new EntityStore(grid) { Cities = Cities, Gates = Gates, Roads = Roads, TallGrass = TallGrass };
        foreach (var item in Items)
        {
            token.ThrowIfCancellationRequested();
            if (removed.Contains(item.Id))
                continue;
            if (Footprint(item) is { } footprint)
                copy.footprints.Add(item.Id, footprint);
            copy.Add(item);
        }
        return copy;
    }

    public bool Remove(string id)
    {
        if (!entities.Remove(id, out var entity))
            return false;
        foreach (int index in Indices(entity))
        {
            var bucket = tiles[index];
            bucket.Remove(entity);
            if (bucket.Count == 0)
                tiles.Remove(index);
        }
        footprints.Remove(id);
        return true;
    }

    private IEnumerable<int> Indices(WorldEntity entity)
    {
        if (Footprint(entity) is { } footprint)
        {
            foreach (var point in footprint)
                yield return grid.Index(point.X, point.Y);
            yield break;
        }
        var area = entity.Area;
        for (int y = area.Y; y < area.Bottom; y++)
            for (int x = area.X; x < area.Right; x++)
                yield return grid.Index(x, y);
    }
}
