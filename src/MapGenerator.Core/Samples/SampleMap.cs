using System;
using System.Collections.Generic;
using System.Threading;

namespace MapGenerator.Core;

public sealed class SampleMap
{
    private static readonly Grid Size = new(512, 512);
    public Layer<short> Elevation { get; }
    public Layer<byte> Terrain { get; }
    public Layer<byte> Occupation { get; } = new(Size);

    private SampleMap()
    {
        Elevation = new(Size);
        Terrain = new(Size);
    }

    // Share the completed terrain, but never overwrite the reference reservations.
    internal SampleMap(SampleMap source, PlacementStudy study)
    {
        Elevation = source.Elevation;
        Terrain = source.Terrain;
        byte id = 0;
        foreach (var site in study.Sites)
        {
            var a = site.Area;
            Reserve(checked(++id), a.X + a.Width / 2, a.Y + a.Height / 2, a.Width);
        }
    }

    public static SampleMap Create(long budgetBytes = long.MaxValue, int threads = 0,
        int blockSize = 64, CancellationToken token = default, Action<int>? progress = null)
    {
        MemoryBudget.Check(Layer<short>.RequiredBytes(Size) + 2 * Layer<byte>.RequiredBytes(Size), budgetBytes);
        token.ThrowIfCancellationRequested();
        var blocks = new BlockLayout(Size, blockSize);
        var map = new SampleMap();
        int finished = 0, last = 0;
        var gate = new object();
        progress?.Invoke(0);
        void BuildBlock(int index, CancellationToken ct)
        {
            map.BuildTerrain(blocks[index], ct);
            if (progress == null)
                return;
            lock (gate)
            {
                int percent = (int)(++finished * 99L / blocks.Count);
                if (percent <= last)
                    return;
                last = percent;
                progress(percent);
            }
        }

        GenerationScheduler.Run([
            new GenerationStep("terrain", [], blocks.Count, BuildBlock),
            new GenerationStep("sites", ["terrain"], 1, (_, _) => map.ReserveSites())
        ], threads, token);
        token.ThrowIfCancellationRequested();
        progress?.Invoke(100);
        return map;
    }

    public static IReadOnlyList<(int X, int Y, int Size)> Sites { get; } =
        Array.AsReadOnly(new[] { (110, 220, 40), (380, 222, 40), (135, 355, 40), (404, 333, 20) });

    private void ReserveSites()
    {
        byte id = 0;
        foreach (var (x, y, size) in Sites)
            Reserve(++id, x, y, size);
    }

    private void Reserve(byte id, int centerX, int centerY, int width)
    {
        for (int y = centerY - width / 2; y < centerY + width / 2; y++)
            for (int x = centerX - width / 2; x < centerX + width / 2; x++)
                Occupation[x, y] = id;
    }

    private void BuildTerrain(Block block, CancellationToken token)
    {
        for (int y = block.Top; y < block.Bottom; y++)
        {
            token.ThrowIfCancellationRequested();
            double t = y - 80;
            double riverX = 256 + 21 * Math.Sin(t / 34) + 7 * Math.Sin(t / 10);
            for (int x = block.Left; x < block.Right; x++)
            {
                double hills = 24 * ValueNoise.Sample(x, y, 48) + 11 * ValueNoise.Sample(x, y, 17)
                    + 5 * ValueNoise.Sample(x, y, 7) + 2 * ValueNoise.Sample(x, y, 3);
                double coast = 465 - 155 * Bell((x - 256) / 88.0) + 19 * Math.Sin(x / 28.0) + hills - y;
                double axis = 80 + 21 * Math.Sin((x - 155) / 34.0) + hills * 0.6;
                double peaks = Bell((y - axis) / 49) * (235 + hills * 3);
                double altitude = Math.Min(coast, 32 + (410 - y) * 0.09 + peaks + hills);
                Ground ground = altitude switch
                {
                    <= 0 => Ground.Sea,
                    > 165 => Ground.Ridge,
                    _ => Ground.Land
                };
                if (ground != Ground.Sea && y >= 80 && Math.Abs(x - riverX) <= 2 + t / 95)
                {
                    altitude = Math.Min(altitude, Math.Max(1, 325 - y));
                    ground = Ground.River;
                }
                Elevation[x, y] = (short)Math.Round(altitude);
                Terrain[x, y] = (byte)ground;
            }
        }
    }

    private static double Bell(double distance) => Math.Exp(-distance * distance);
}
