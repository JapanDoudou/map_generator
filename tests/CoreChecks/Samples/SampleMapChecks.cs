using MapGenerator.Core;
using static Assertions;

internal static class SampleMapChecks
{
    internal static void Run()
    {
        var sample = SampleMap.Create();
        Check(sample.Terrain.Grid == new Grid(512, 512), "MG-010 dimensions");
        Check(sample.Terrain[256, 480] == (byte)Ground.Sea, "MG-010 bay");
        Check(sample.Terrain[256, 80] == (byte)Ground.River, "MG-010 spring");
        Check(sample.Terrain[155, 80] == (byte)Ground.Ridge, "MG-010 ridge");
        Check(sample.Elevation[155, 80] > sample.Elevation[110, 220], "MG-010 elevation");
        Reject<ArgumentException>(() => SampleMap.Create(512 * 512 * 4 - 1), "MG-010 total budget");
        for (int y = 0; y < 512; y++)
            for (int x = 0; x < 512; x++)
            {
                int expected = (x, y) switch
                {
                    ( >= 90 and < 130, >= 200 and < 240) => 1,
                    ( >= 360 and < 400, >= 202 and < 242) => 2,
                    ( >= 115 and < 155, >= 335 and < 375) => 3,
                    ( >= 394 and < 414, >= 323 and < 343) => 4,
                    _ => 0
                };
                Check(sample.Occupation[x, y] == expected, "MG-010 footprint");
                if (expected != 0)
                    Check(sample.Terrain[x, y] == (byte)Ground.Land, "MG-010 dry");
            }

        var reached = new HashSet<(int x, int y)> { (256, 80) };
        var water = new Queue<(int x, int y)>(reached);
        while (water.TryDequeue(out var cell))
        {
            var (x, y) = cell;
            foreach (var (nx, ny) in new[] { (x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1) })
            {
                if ((uint)nx >= 512 || (uint)ny >= 512)
                    continue;
                var ground = (Ground)sample.Terrain[nx, ny];
                if (ground is Ground.River or Ground.Sea && reached.Add((nx, ny)))
                    water.Enqueue((nx, ny));
            }
        }
        Check(reached.Contains((256, 480)), "MG-010 river reaches bay");

        foreach (int threads in new[] { 1, 2, 4, 0 })
        {
            var other = SampleMap.Create(threads: threads, blockSize: 73);
            for (int y = 0; y < 512; y++)
                for (int x = 0; x < 512; x++)
                    Check(other.Terrain[x, y] == sample.Terrain[x, y] && other.Elevation[x, y] == sample.Elevation[x, y]
                        && other.Occupation[x, y] == sample.Occupation[x, y], "MG-012 sample");
        }
    }
}
