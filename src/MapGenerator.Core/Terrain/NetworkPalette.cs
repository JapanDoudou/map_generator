using System;
using System.Threading;

namespace MapGenerator.Core;

public static class NetworkPalette
{
    internal static int LandmarkEntrance(LandmarkKind kind) => kind == LandmarkKind.Ruin ? 0xffc989 : 0x66f4ff;
    internal const int LinkedCamp = 0xff8d38;
    internal const int IsolatedCamp = 0xb7ed43;
    internal const int DungeonEntrance = 0xff66ef;

    // Cartographic outlines and landing markers do not enlarge the physical footprint.
    public static byte[] Render(NaturalTerrain terrain, ReadOnlySpan<byte> natural, NaturalNetwork network,
        CancellationToken token = default)
    {
        var grid = terrain.Relief.Elevation.Grid;
        if (natural.Length != checked(3 * grid.Count))
            throw new ArgumentException("Expected one RGB triplet per tile.", nameof(natural));
        var colors = new byte[natural.Length];
        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            for (int x = 0; x < grid.Width; x++)
            {
                int i = 3 * grid.Index(x, y);
                int overlay = terrain.Coast[x, y] switch
                {
                    CoastKind.Landing => 0x5be6ff,
                    CoastKind.Beach => 0xf6d982,
                    CoastKind.Cliff => 0xc893f5,
                    _ when terrain.Wetlands[x, y] == WetlandKind.Marsh => 0x94d168,
                    _ when terrain.Wetlands[x, y] == WetlandKind.Floodplain => 0x729aff,
                    _ => 0
                };
                if (overlay != 0)
                {
                    colors[i] = (byte)(overlay >> 16);
                    colors[i + 1] = (byte)(overlay >> 8);
                    colors[i + 2] = (byte)overlay;
                    continue;
                }
                colors[i] = (byte)(natural[i] / 2 + 12);
                colors[i + 1] = (byte)(natural[i + 1] / 2 + 21);
                colors[i + 2] = (byte)(natural[i + 2] / 2 + 29);
            }
        }
        DrawRoads(colors, grid, network, token);
        foreach (var bridge in terrain.Bridges)
        {
            token.ThrowIfCancellationRequested();
            foreach (var point in bridge.Axis)
                Disk(colors, grid, point, 2, 0x221f23);
            foreach (var point in bridge.Axis)
                Disk(colors, grid, point, 1, 0xffb64b);
            Landing(bridge.Axis[0]);
            Landing(bridge.Axis[^1]);
        }
        foreach (var dungeon in network.Dungeons)
        {
            token.ThrowIfCancellationRequested();
            var area = dungeon.Area;
            for (int y = area.Y; y < area.Bottom; y++)
                for (int x = area.X; x < area.Right; x++)
                    Disk(colors, grid, new(x, y), 0, 0x81285e);
            Disk(colors, grid, dungeon.Entrance, 0, DungeonEntrance);
        }
        foreach (var camp in network.Camps)
        {
            token.ThrowIfCancellationRequested();
            var area = camp.Area;
            for (int y = area.Y; y < area.Bottom; y++)
                for (int x = area.X; x < area.Right; x++)
                    Disk(colors, grid, new(x, y), 0, camp.Connected ? 0x913b14 : 0x537525);
            Disk(colors, grid, camp.Entrance, 0, camp.Connected ? LinkedCamp : IsolatedCamp);
        }
        foreach (var site in network.Landmarks)
        {
            token.ThrowIfCancellationRequested();
            var area = site.Area;
            for (int y = area.Y; y < area.Bottom; y++)
                for (int x = area.X; x < area.Right; x++)
                    Disk(colors, grid, new(x, y), 0, site.Kind == LandmarkKind.Ruin ? 0xad6944 : 0x238b9d);
            Disk(colors, grid, site.Entrance, 0, LandmarkEntrance(site.Kind));
        }
        foreach (var gate in terrain.Frontiers.Crossings)
        {
            token.ThrowIfCancellationRequested();
            int color = gate.Geographic ? 0xff9242 : 0xff58c5;
            Disk(colors, grid, gate.A, 0, color);
            Disk(colors, grid, gate.B, 0, color);
        }
        return colors;

        void Landing(RoadPoint point)
        {
            Disk(colors, grid, point, 5, 0x221f23);
            Disk(colors, grid, point, 4, 0xffb64b);
            Disk(colors, grid, point, 2, 0xffffff);
        }
    }

    private static void DrawRoads(byte[] colors, Grid grid, NaturalNetwork network, CancellationToken token)
    {
        int scale = Math.Clamp(Math.Min(grid.Width, grid.Height) / 512, 1, 4);
        foreach (var point in network.Cells.Keys)
        {
            token.ThrowIfCancellationRequested();
            Disk(colors, grid, point, scale, 0x221f23);
        }
        foreach (var (point, kind) in network.Cells)
        {
            token.ThrowIfCancellationRequested();
            Disk(colors, grid, point, scale - 1, kind == RoadKind.Main ? 0xfff1c4 : 0xe7b27c);
        }
        foreach (var site in network.Sites)
        {
            token.ThrowIfCancellationRequested();
            var area = site.Area;
            var center = new RoadPoint(area.X + area.Width / 2, area.Y + area.Height / 2);
            bool city = site.Kind == SettlementKind.City;
            int radius = city ? 4 * scale : 3 * scale;
            Disk(colors, grid, center, radius + 2 * scale, 0x162432);
            Disk(colors, grid, center, radius + scale, 0xfff6df);
            Disk(colors, grid, center, radius, city ? 0xff745c : 0x5df4bc);
        }
        foreach (var point in network.Gates)
            Disk(colors, grid, point, 0, 0xffffff);
    }

    private static void Disk(byte[] colors, Grid grid, RoadPoint point, int radius, int rgb)
    {
        for (int y = Math.Max(0, point.Y - radius); y <= Math.Min(point.Y + radius, grid.Height - 1); y++)
            for (int x = Math.Max(0, point.X - radius); x <= Math.Min(point.X + radius, grid.Width - 1); x++)
            {
                int dx = x - point.X, dy = y - point.Y;
                if (dx * dx + dy * dy > radius * radius)
                    continue;
                int index = 3 * grid.Index(x, y);
                colors[index] = (byte)(rgb >> 16);
                colors[index + 1] = (byte)(rgb >> 8);
                colors[index + 2] = (byte)rgb;
            }
    }
}
