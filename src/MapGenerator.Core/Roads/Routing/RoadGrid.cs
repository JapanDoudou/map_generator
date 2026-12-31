using System;
using System.Threading;

namespace MapGenerator.Core;

public readonly record struct RoadTile(Ground Terrain = Ground.Land, double Grade = 0,
    bool Forest = false, bool Reserved = false, double Depth = 0, double Resistance = 0);

public sealed record RoadWeights(double Base = 1, double Clearing = 2, double Slope = 1, double MaxGrade = 1);

public sealed class RoadGrid
{
    private readonly Layer<double> costs;
    private readonly RoadTile[] tiles;
    internal FrontierMap? Frontiers { get; init; }
    public Grid Grid => costs.Grid;
    public double Minimum { get; }
    public double this[int x, int y] => costs[x, y];
    public RoadTile Tile(int x, int y) => tiles[Grid.Index(x, y)];

    public RoadGrid(Grid grid, Func<int, int, RoadTile> sample, RoadWeights? weights = null,
        CancellationToken token = default)
    {
        weights ??= new();
        bool invalid = weights.Base <= 0 || weights.Clearing < 0 || weights.Slope < 0 || weights.MaxGrade < 0;
        if (invalid ||
            !double.IsFinite(weights.Base + weights.Clearing + weights.Slope + weights.MaxGrade))
            throw new ArgumentOutOfRangeException(nameof(weights));

        Minimum = weights.Base;
        costs = new(grid);
        tiles = new RoadTile[grid.Count];
        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
            {
                var tile = sample(x, y);
                if (tile.Grade < 0 || tile.Depth < 0 || tile.Resistance < 0 ||
                    !double.IsFinite(tile.Grade + tile.Depth + tile.Resistance))
                    throw new ArgumentOutOfRangeException(nameof(sample));
                tiles[grid.Index(x, y)] = tile;
                if (tile.Terrain != Ground.Land || tile.Reserved || tile.Grade > weights.MaxGrade)
                {
                    costs[x, y] = double.PositiveInfinity;
                    continue;
                }
                double clearing = tile.Forest ? weights.Clearing : 0;
                costs[x, y] = Minimum + tile.Resistance + weights.Slope * tile.Grade * tile.Grade + clearing;
            }
        }
    }
}
