using System;

namespace MapGenerator.Core;

public enum PreviewLayer { Composite, Elevation, Terrain, Sites, Placement }

public static class SamplePalette
{
    public static int Color(SampleMap map, int x, int y, PreviewLayer layer)
    {
        int site = map.Occupation[x, y];
        var terrain = (Ground)map.Terrain[x, y];
        int height = map.Elevation[x, y];
        if (layer == PreviewLayer.Elevation)
            return Math.Clamp((height + 200) * 255 / 650, 0, 255) * 0x010101;
        if (layer == PreviewLayer.Terrain)
            return terrain switch
            {
                Ground.Sea => 0x225d83,
                Ground.River => 0x58dfe6,
                Ground.Ridge => 0xb9a890,
                _ => 0x739f72
            };
        if (layer == PreviewLayer.Sites)
            return site switch { 0 => 0x233640, 4 => 0xffcd6c, _ => 0xff825a };
        if (site != 0 && layer != PreviewLayer.Placement)
        {
            if (map.Occupation[x - 1, y] != site || map.Occupation[x + 1, y] != site ||
                map.Occupation[x, y - 1] != site || map.Occupation[x, y + 1] != site)
                return 0x503b38;
            if (x % 10 < 3 || y % 10 < 4)
                return 0xffe6af;
            if (y % 10 == 9 || x % 10 == 9)
                return 0x734339;
            return y % 10 < 6 ? 0xf59a58 : 0xbc5032;
        }

        if (terrain == Ground.River)
            return 0x238eb4;
        if (terrain == Ground.Sea)
            return height switch
            {
                > -3 => 0xc3efe2,
                > -10 => 0x66ccca,
                > -24 => 0x35aab7,
                > -50 => 0x207ea0,
                > -90 => 0x185b80,
                _ => 0x123f63
            };

        int tint = height switch
        {
            < 6 => 0xf6dfa2,
            < 25 => 0xc5d584,
            < 44 => 0x96bf76,
            < 62 => 0x70a66b,
            < 90 => 0x518867,
            < 125 => 0x386f59,
            < 166 => 0x809262,
            < 205 => 0xb5a375,
            < 240 => 0xb08b69,
            < 280 => 0x91786c,
            < 315 => 0xabb2ac,
            _ => 0xf4f5ea
        };
        int west = map.Elevation[Math.Max(0, x - 1), y];
        int north = map.Elevation[x, Math.Max(0, y - 1)];
        int light = Math.Clamp((2 * height - west - north) * 5, -55, 50);
        int Shade(int channel) => Math.Clamp((channel & 255) + light, 0, 255);
        return (Shade(tint >> 16) << 16) | (Shade(tint >> 8) << 8) | Shade(tint);
    }
}
