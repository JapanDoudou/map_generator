using System;

namespace MapGenerator.Core;

public sealed record Grid
{
    public int Width { get; }
    public int Height { get; }
    public double UnitsPerTile { get; }
    public double MetersPerTile { get; }
    [System.Text.Json.Serialization.JsonIgnore]
    public int Count => Width * Height;

    public Grid(int width, int height, double unitsPerTile = 1, double metersPerTile = 1)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        if ((long)width * height > Array.MaxLength)
            throw new ArgumentOutOfRangeException(nameof(width), "Grid exceeds array capacity.");
        if (!double.IsFinite(unitsPerTile) || unitsPerTile <= 0)
            throw new ArgumentOutOfRangeException(nameof(unitsPerTile));
        if (!double.IsFinite(metersPerTile) || metersPerTile <= 0)
            throw new ArgumentOutOfRangeException(nameof(metersPerTile));

        Width = width;
        Height = height;
        UnitsPerTile = unitsPerTile;
        MetersPerTile = metersPerTile;
    }

    public double ToUnits(double tiles) => tiles * UnitsPerTile;
    public double ToMeters(double tiles) => tiles * MetersPerTile;

    internal int Index(int x, int y)
    {
        if ((uint)x >= Width)
            throw new ArgumentOutOfRangeException(nameof(x));
        if ((uint)y >= Height)
            throw new ArgumentOutOfRangeException(nameof(y));
        return y * Width + x;
    }
}
