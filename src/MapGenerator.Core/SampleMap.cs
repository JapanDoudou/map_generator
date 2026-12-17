using System;

namespace MapGenerator.Core;

public enum Ground : byte { Land, Ridge, River, Sea }

public sealed class SampleMap
{
    private static readonly Grid Size = new(512, 512);
    public Layer<short> Elevation { get; } = new(Size);
    public Layer<byte> Terrain { get; } = new(Size);
    public Layer<byte> Occupation { get; } = new(Size);

    private SampleMap() { }

    public static SampleMap Create(long budgetBytes = long.MaxValue)
    {
        MemoryBudget.Check(Layer<short>.RequiredBytes(Size) + 2 * Layer<byte>.RequiredBytes(Size), budgetBytes);
        var map = new SampleMap();
        map.BuildTerrain();
        map.Reserve(1, 110, 220, 40);
        map.Reserve(2, 380, 222, 40);
        map.Reserve(3, 135, 355, 40);
        map.Reserve(4, 404, 333, 20);
        return map;
    }

    private void Reserve(byte id, int centerX, int centerY, int width)
    {
        for (int y = centerY - width / 2; y < centerY + width / 2; y++)
        for (int x = centerX - width / 2; x < centerX + width / 2; x++)
            Occupation[x,y] = id;
    }

    private void BuildTerrain()
    {
        for (int y = 0; y < Size.Height; y++)
        {
            double t = y - 80;
            double riverX = 256 + 21 * Math.Sin(t / 34) + 7 * Math.Sin(t / 10);
            for (int x = 0; x < Size.Width; x++)
            {
                double hills = 24 * ValueNoise.Sample(x, y, 48) + 11 * ValueNoise.Sample(x, y, 17)
                    + 5 * ValueNoise.Sample(x, y, 7) + 2 * ValueNoise.Sample(x, y, 3);
                double coast = 465 - 155 * Bell((x - 256) / 88.0) + 19 * Math.Sin(x / 28.0) + hills - y;
                double axis = 80 + 21 * Math.Sin((x - 155) / 34.0) + hills * 0.6;
                double peaks = Bell((y - axis) / 49) * (235 + hills * 3);
                double altitude = Math.Min(coast, 32 + (410 - y) * 0.09 + peaks + hills);
                Ground ground = altitude <= 0 ? Ground.Sea : altitude > 165 ? Ground.Ridge : Ground.Land;
                if (ground != Ground.Sea && y >= 80 && Math.Abs(x - riverX) <= 2 + t / 95)
                {
                    altitude = Math.Min(altitude, Math.Max(1, 325 - y));
                    ground = Ground.River;
                }
                Elevation[x,y] = (short)Math.Round(altitude);
                Terrain[x,y] = (byte)ground;
            }
        }
    }

    private static double Bell(double distance) => Math.Exp(-distance * distance);
}
