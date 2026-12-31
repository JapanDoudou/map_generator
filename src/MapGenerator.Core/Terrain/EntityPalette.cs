using System;
using System.Threading;

namespace MapGenerator.Core;

public static class EntityPalette
{
    public static byte[] Render(EntityStore entities, ReadOnlySpan<byte> natural, CancellationToken token = default)
    {
        var grid = entities.Grid;
        if (natural.Length != checked(3 * grid.Count))
            throw new ArgumentException("Expected one RGB triplet per tile.", nameof(natural));
        var colors = new byte[natural.Length];
        for (int y = 0; y < grid.Height; y++)
        {
            token.ThrowIfCancellationRequested();
            int start = 3 * y * grid.Width;
            for (int i = start; i < start + 3 * grid.Width; i++)
                colors[i] = (byte)(natural[i] / 3 + 14);
        }
        Draw(entities, (x, y, rgb) =>
        {
            int i = 3 * grid.Index(x, y);
            colors[i] = (byte)(rgb >> 16);
            colors[i + 1] = (byte)((rgb >> 8) & 255);
            colors[i + 2] = (byte)(rgb & 255);
        }, token);
        return colors;
    }

    private static void DrawStreets(CityLayout city, Action<int, int, int> paint, CancellationToken token)
    {
        foreach (var point in city.Footprint)
        {
            token.ThrowIfCancellationRequested();
            paint(point.X, point.Y, 0x527f76);
        }
        foreach (var point in city.Streets)
        {
            token.ThrowIfCancellationRequested();
            paint(point.X, point.Y, 0xfff1c4);
        }
        var a = city.Plaza;
        for (int y = a.Y; y < a.Bottom; y++)
            for (int x = a.X; x < a.Right; x++)
                paint(x, y, 0xe7b27c);
    }

    internal static void Draw(EntityStore entities, Action<int, int, int> paint, CancellationToken token)
    {
        if (entities.TallGrass is { } grass)
            for (int y = 0; y < grass.Grid.Height; y++)
            {
                token.ThrowIfCancellationRequested();
                for (int x = 0; x < grass.Grid.Width; x++)
                    if (grass[x, y] != 0)
                        paint(x, y, 0xc5d659);
            }
        // Draw reservations before their contents, regardless of insertion order.
        foreach (var item in entities.Items)
            if (item.Model.Key is "city" or "village" && entities.Footprint(item) == null)
                Fill(item, item.Model.Key == "city" ? 0x42caff : 0x5df4bc);
        foreach (var road in entities.Roads)
        {
            token.ThrowIfCancellationRequested();
            paint(road.X, road.Y, 0xfff1c4);
        }
        foreach (var city in entities.Cities)
            DrawStreets(city, paint, token);
        foreach (var gate in entities.Gates)
            paint(gate.X, gate.Y, 0xff745c);
        foreach (var item in entities.Items)
            if (item.Model.Key is not ("city" or "village"))
            {
                int color = item.Model.Key switch
                {
                    "iron" => 0x239ebe,
                    "outcrop" => 0x939db4,
                    "oak" => 0x52be60,
                    "pine" => 0x28a984,
                    "palm" => 0x95d84b,
                    "hotel" => 0xbb91ff,
                    "grocer" => 0x9ce45a,
                    "smith" => 0xff8844,
                    _ => 0xffcc45
                };
                Fill(item, color);
                int anchor = item.Model.Key switch
                {
                    "berry" => 0xfa4859,
                    "iron" => 0x62e5ff,
                    _ when item.Model.IsTree => 0x97603c,
                    _ when item.Model.IsRock => 0xdae1ed,
                    _ => 0xff41a6
                };
                paint(item.X, item.Y, anchor);
            }

        void Fill(WorldEntity item, int color)
        {
            var area = item.Area;
            for (int y = area.Y; y < area.Bottom; y++)
            {
                token.ThrowIfCancellationRequested();
                for (int x = area.X; x < area.Right; x++)
                    paint(x, y, color);
            }
        }
    }
}
