using System.Linq;
using System;
using System.Collections.Generic;
using System.Threading;

namespace MapGenerator.Core;

public sealed record CityPreview(CityLayout Layout, byte[] Colors)
{
    public static CityPreview Generate(CityProfile profile, ulong seed, int relief, IReadOnlyList<Heading> entrances,
        CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(entrances);
        profile.Validate();
        int amplitude = relief switch
        {
            0 => 0,
            1 => 45,
            2 => 210,
            _ => throw new ArgumentOutOfRangeException(nameof(relief))
        };
        int side = profile.Side;
        var grid = new Grid(side, side);
        var heights = new Layer<short>(grid);
        var colors = new byte[3 * grid.Count];
        var noise = new PerlinNoise(seed);
        for (int y = 0; y < side; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < side; x++)
            {
                short height = (short)(noise.Sample(x / 16.0, y / 16.0) * amplitude);
                heights[x, y] = height;
                int shade = Math.Clamp(height / 2, -40, 70);
                int i = 3 * grid.Index(x, y);
                colors[i] = (byte)(59 + shade);
                colors[i + 1] = (byte)(106 + shade);
                colors[i + 2] = (byte)(91 + shade);
            }
        }
        var gates = new List<Gate>();
        foreach (var direction in entrances)
            gates.Add(TownEntrance.Create(side / 2, side / 2, side, direction, 1).Threshold);
        var layout = CityGenerator.Generate(new(profile, seed, 1, new(0, 0, side, side), heights, gates), token);
        var store = new EntityStore(grid)
        {
            Cities = [layout],
            Gates = gates.Select(g => new RoadPoint(g.X, g.Y))
        };
        foreach (var house in layout.Houses)
            store.Add(house);
        EntityPalette.Draw(store, Paint, token);
        return new(layout, colors);

        void Paint(int x, int y, int rgb)
        {
            int i = 3 * grid.Index(x, y);
            colors[i] = (byte)(rgb >> 16);
            colors[i + 1] = (byte)(rgb >> 8);
            colors[i + 2] = (byte)rgb;
        }
    }
}
