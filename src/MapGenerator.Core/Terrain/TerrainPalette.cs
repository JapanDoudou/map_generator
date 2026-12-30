using System;
using System.Threading;

namespace MapGenerator.Core;

public static class TerrainPalette
{
    private static readonly (double Height, int Color)[] Stops =
    [
        (-1,0x102943),(-0.55,0x185377),(-0.18,0x258ba0),(-0.04,0x60bfbf),(0,0x9addce),
        (0.001,0xf3dba0),(0.035,0xc0c97a),(0.12,0x62965a),(0.23,0x346951),
        (0.35,0x7d9457),(0.48,0xb7a675),(0.62,0x997861),(0.76,0x796c67),
        (0.87,0xd3cfc5),(1,0xffffff)
    ];

    public static byte[] RenderNatural(NaturalTerrain terrain, TerrainSettings settings, CancellationToken token = default)
    {
        var colors = RenderDrained(terrain.Relief, settings, terrain.Water, token);
        var grid = terrain.Relief.Elevation.Grid;
        PaintChannels(terrain.Rivers, terrain.Currents, colors, token);
        var sources = terrain.Runoff.Sources;
        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
            {
                if (sources[x, y] == 0)
                    continue;
                // A dark rim keeps the cyan point visible against snow and grass.
                for (int j = Math.Max(0, y - 2); j <= Math.Min(y + 2, grid.Height - 1); j++)
                    for (int i = Math.Max(0, x - 2); i <= Math.Min(x + 2, grid.Width - 1); i++)
                    {
                        int distance = (x - i) * (x - i) + (y - j) * (y - j);
                        if (distance > 4 || terrain.Downstream[i, j] == FlowDirections.Outlet)
                            continue;
                        bool center = distance <= 1 || sources[i, j] != 0;
                        int index = 3 * grid.Index(i, j);
                        colors[index] = 10;
                        colors[index + 1] = center ? (byte)230 : (byte)61;
                        colors[index + 2] = center ? (byte)255 : (byte)118;
                    }
            }
        }
        return colors;
    }

    private static void PaintChannels(RiverMap rivers, RiverCurrents currents, byte[] colors, CancellationToken token)
    {
        var grid = rivers.Width.Grid;
        for (int index = 0; index < grid.Count; index++)
        {
            token.ThrowIfCancellationRequested();
            int x = index % grid.Width, y = index / grid.Width;
            byte width = rivers.Footprint[x, y];
            if (width == 0)
                continue;
            ChannelColor(colors.AsSpan(3 * index, 3), rivers, currents, x, y);
        }
    }

    internal static void ChannelColor(Span<byte> colors, RiverMap rivers, RiverCurrents currents, int x, int y)
    {
        byte width = rivers.Footprint[x, y];
        byte kind = currents.Kind[x, y];
        if (kind is RiverCurrents.Rapids or RiverCurrents.Waterfall)
        {
            colors[0] = kind == RiverCurrents.Waterfall ? (byte)255 : (byte)111;
            colors[1] = 239;
            colors[2] = 255;
            return;
        }
        bool stream = width == 1;
        bool bank = rivers.Width[x, y] == 0;
        colors[0] = bank ? (byte)71 : (byte)24;
        colors[1] = stream || bank ? (byte)177 : (byte)130;
        colors[2] = stream || bank ? (byte)207 : (byte)186;
    }

    public static byte[] Render(Heightmap map, TerrainSettings settings, CancellationToken token = default)
    {
        var water = PriorityFlood.Compute(map.Elevation, settings.SeaLevelMeters, token: token);
        return RenderDrained(map, settings, water, token);
    }

    public static byte[] RenderDrained(Heightmap map, TerrainSettings settings, DrainageMap drainage, CancellationToken token = default)
    {
        var heights = map.Elevation;
        var grid = heights.Grid;
        if (grid != drainage.Surface.Grid)
            throw new ArgumentException("Drainage and relief grids differ.", nameof(drainage));
        var colors = new byte[checked(grid.Count * 3)];
        int index = 0;
        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
            {
                if (drainage.IsLake(x, y))
                {
                    int depth = drainage.Surface[x, y] - heights[x, y];
                    double shallow = Math.Exp(-depth / 200.0);
                    colors[index++] = (byte)(18 + 62 * shallow);
                    colors[index++] = (byte)(94 + 112 * shallow);
                    colors[index++] = (byte)(155 + 65 * shallow);
                    continue;
                }
                HeightColor(colors.AsSpan(index, 3), heights, settings, x, y);
                index += 3;
            }
        }
        return colors;
    }

    internal static void HeightColor(Span<byte> colors, Layer<short> heights, TerrainSettings settings, int x, int y)
    {
        var grid = heights.Grid;
        int relative = heights[x, y] - settings.SeaLevelMeters;
        int range = relative > 0 ? settings.MaximumMeters - settings.SeaLevelMeters : settings.SeaLevelMeters - settings.MinimumMeters;
        double level = (double)relative / range;
        double slope = heights[Math.Min(x + 1, grid.Width - 1), y] - heights[Math.Max(0, x - 1), y]
            + heights[x, Math.Min(y + 1, grid.Height - 1)] - heights[x, Math.Max(0, y - 1)];
        double shade = relative > 0 ? 1 + 0.38 * Math.Tanh(slope / 240) : 1;
        WriteColor(colors, level, shade, Stops);
    }

    internal static void HeatColor(Span<byte> colors, short temperature) =>
        WriteColor(colors, Math.Clamp((int)temperature, -25, 40), 1, Thermal);

    private static readonly (double Height, int Color)[] Thermal =
    [
        (-25,0x44387f),(-10,0x427ec2),(0,0x9fe0ed),(10,0xfff0a8),(20,0xffac54),(30,0xe85536),(40,0x902849)
    ];
    private static readonly (double Height, int Color)[] Moisture =
    [
        (0,0x9c492c),(25,0xe49954),(50,0xffe6a3),(75,0x64cec6),(100,0x2868b8)
    ];
    private static readonly (double Height, int Color)[] Vegetation =
    [
        (0,0xe8d7af),(25,0xc0cf85),(50,0x72b775),(75,0x268868),(100,0x094637)
    ];

    public static (byte[] Temperature, byte[] Humidity, byte[] Forest) RenderClimate(
        NaturalTerrain terrain, CancellationToken token = default) => RenderClimate(terrain, null, token);

    public static (byte[] Temperature, byte[] Humidity, byte[] Forest) RenderClimate(
        NaturalTerrain terrain, ulong? previewSeed, CancellationToken token)
    {
        var grid = terrain.Relief.Elevation.Grid;
        var anchors = previewSeed.HasValue ? PoissonDisk.Sample(grid, previewSeed.Value, ForestGenerator.SpacingTiles, token: token) : null;
        var heat = new byte[checked(3 * grid.Count)];
        var humidity = new byte[heat.Length];
        var forest = new byte[heat.Length];
        var map = terrain.Climate;
        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
            {
                int i = 3 * grid.Index(x, y);
                if (terrain.Water.IsOcean(x, y) || terrain.Water.IsLake(x, y) || terrain.Rivers.Footprint[x, y] > 0)
                {
                    heat[i] = humidity[i] = forest[i] = 18;
                    heat[i + 1] = humidity[i + 1] = forest[i + 1] = 47;
                    heat[i + 2] = humidity[i + 2] = forest[i + 2] = 67;
                    continue;
                }
                HeatColor(heat.AsSpan(i, 3), map.TemperatureC[x, y]);
                WriteColor(humidity.AsSpan(i, 3), map.Humidity[x, y], 1, Moisture);
                if (anchors?[x, y] == 1)
                {
                    forest[i] = 255;
                    forest[i + 1] = 65;
                    forest[i + 2] = 166;
                    continue;
                }
                WriteColor(forest.AsSpan(i, 3), map.Forest[x, y], 1, Vegetation);
            }
        }
        return (heat, humidity, forest);
    }

    private static readonly int[] BiomeColors = [0x122f43, 0xdbe8ed, 0x387070, 0xb5ca71, 0xf3cb84, 0x509552, 0xd89a47, 0x0b543b];

    internal static int BiomeColor(byte type) => BiomeColors[type];

    public static byte[] RenderBiomes(NaturalTerrain terrain, CancellationToken token = default)
    {
        var types = terrain.Biomes.Types;
        var grid = types.Grid;
        var pixels = new byte[checked(3 * grid.Count)];
        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
            {
                int i = 3 * grid.Index(x, y);
                int color = BiomeColors[terrain.Rivers.Footprint[x, y] == 0 ? types[x, y] : 0];
                byte owner = terrain.Biomes.Regions[x, y];
                if (owner != 0 && terrain.Rivers.Footprint[x, y] == 0)
                {
                    bool left = x > 0 && DifferentRegion(x - 1, y, owner);
                    bool above = y > 0 && DifferentRegion(x, y - 1, owner);
                    if (left || above)
                        color = 0x493c42;
                }
                pixels[i] = (byte)(color >> 16);
                pixels[i + 1] = (byte)((color >> 8) & 255);
                pixels[i + 2] = (byte)(color & 255);
            }
        }
        return pixels;

        bool DifferentRegion(int x, int y, byte owner)
        {
            byte neighbor = terrain.Biomes.Regions[x, y];
            return neighbor != 0 && neighbor != owner && terrain.Rivers.Footprint[x, y] == 0;
        }
    }

    private static void WriteColor(Span<byte> output, double level, double shade, (double Height, int Color)[] stops)
    {
        int upper = 1;
        while (stops[upper].Height < level)
            upper++;
        var low = stops[upper - 1];
        var high = stops[upper];
        double t = (level - low.Height) / (high.Height - low.Height);
        for (int shift = 16; shift >= 0; shift -= 8)
        {
            double channel = double.Lerp((low.Color >> shift) & 255, (high.Color >> shift) & 255, t);
            output[2 - shift / 8] = (byte)Math.Clamp(channel * shade, 0, 255);
        }
    }
}
