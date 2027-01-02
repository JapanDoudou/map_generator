using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

namespace MapGenerator.Core;

internal sealed class StagePreview(Grid grid, StageObserver observer, CancellationToken token)
{
    private static readonly string[] Names = ["Relief", "Sources", "Rivières", "Température", "Biomes", "Ponts", "Villes et routes", "Entités"];
    internal static string FirstStage => Names[0];
    private readonly int width = Math.Min(1024, grid.Width);
    private readonly int height = Math.Min(1024, grid.Height);
    private readonly byte[] pixels = new byte[3 * Math.Min(1024, grid.Width) * Math.Min(1024, grid.Height)];
    private readonly Stopwatch timer = Stopwatch.StartNew();
    private TimeSpan elapsed;
    private int index;

    internal void Relief(Heightmap map, TerrainSettings settings)
    {
        timer.Stop();
        Scan((x, y, i) => TerrainPalette.HeightColor(pixels.AsSpan(i, 3), map.Elevation, settings, x, y));
        Publish();
    }

    internal void Sources(DrainageMap water, RunoffMap runoff)
    {
        timer.Stop();
        Scan((x, y, i) =>
        {
            if (water.IsLake(x, y))
                Paint(i, 0x46b1cf);
        });
        // Preserve small sources even when downsampling.
        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
                if (runoff.Sources[x, y] != 0)
                    Mark(x, y, 2, 0x00e6ff);
        }
        Publish();
    }

    internal void Rivers(RiverMap rivers, RiverCurrents currents)
    {
        timer.Stop();
        Scan((x, y, i) =>
        {
            if (rivers.Footprint[x, y] > 0)
                TerrainPalette.ChannelColor(pixels.AsSpan(i, 3), rivers, currents, x, y);
        });
        Publish();
    }

    internal void Climate(ClimateMap climate, DrainageMap water, RiverMap rivers)
    {
        timer.Stop();
        Scan((x, y, i) =>
        {
            if (!water.IsOcean(x, y) && !water.IsLake(x, y) && rivers.Footprint[x, y] == 0)
                TerrainPalette.HeatColor(pixels.AsSpan(i, 3), climate.TemperatureC[x, y]);
        });
        Publish();
    }

    internal void Biomes(BiomeMap biomes, RiverMap rivers)
    {
        timer.Stop();
        Scan((x, y, i) =>
        {
            if (rivers.Footprint[x, y] == 0)
                Paint(i, TerrainPalette.BiomeColor(biomes.Types[x, y]));
        });
        Publish();
    }

    internal void Bridges(IReadOnlyList<CoastalBridge> bridges)
    {
        timer.Stop();
        foreach (var bridge in bridges)
            foreach (var point in bridge.Axis)
                Mark(point.X, point.Y, 1, 0xffb64b);
        Publish();
    }

    internal void Network(NaturalNetwork network)
    {
        timer.Stop();
        foreach (var point in network.Cells.Keys)
            Mark(point.X, point.Y, 1, 0xfff1c4);
        foreach (var site in network.Landmarks)
            Mark(site.Entrance.X, site.Entrance.Y, 2, NetworkPalette.LandmarkEntrance(site.Kind));
        foreach (var camp in network.Camps)
            Mark(camp.Entrance.X, camp.Entrance.Y, 2, camp.Connected ? NetworkPalette.LinkedCamp : NetworkPalette.IsolatedCamp);
        foreach (var dungeon in network.Dungeons)
            Mark(dungeon.Entrance.X, dungeon.Entrance.Y, 2, NetworkPalette.DungeonEntrance);
        foreach (var site in network.Sites)
        {
            var area = site.Area;
            Mark(area.X + area.Width / 2, area.Y + area.Height / 2, 6, site.Kind == SettlementKind.City ? 0xff745c : 0x5df4bc);
        }
        Publish();
    }

    internal void Entities(EntityStore entities)
    {
        timer.Stop();
        EntityPalette.Draw(entities, (x, y, color) => Mark(x, y, 0, color), token);
        Publish();
    }

    private void Publish()
    {
        token.ThrowIfCancellationRequested();
        elapsed += timer.Elapsed;
        string name = Names[index++];
        string? next = index < Names.Length ? Names[index] : null;
        observer(new(index, Names.Length, name, next, timer.Elapsed, elapsed, width, height), pixels);
        token.ThrowIfCancellationRequested();
        timer.Restart();
    }

    private void Scan(Action<int, int, int> draw)
    {
        for (int y = 0; y < height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < width; x++)
                draw((int)((long)x * grid.Width / width), (int)((long)y * grid.Height / height), 3 * (y * width + x));
        }
    }

    private void Mark(int x, int y, int radius, int color)
    {
        token.ThrowIfCancellationRequested();
        int cx = (int)((long)x * width / grid.Width);
        int cy = (int)((long)y * height / grid.Height);
        for (int row = Math.Max(0, cy - radius); row <= Math.Min(height - 1, cy + radius); row++)
            for (int col = Math.Max(0, cx - radius); col <= Math.Min(width - 1, cx + radius); col++)
                Paint(3 * (row * width + col), color);
    }

    private void Paint(int i, int color)
    {
        pixels[i] = (byte)(color >> 16);
        pixels[i + 1] = (byte)((color >> 8) & 255);
        pixels[i + 2] = (byte)(color & 255);
    }
}
