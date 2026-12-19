using MapGenerator.Core;
using static Assertions;

internal static class BlockLayoutChecks
{
    internal static void Run()
    {
        var odd = new Grid(513, 257);
        foreach (int threads in new[] { 1, 2, 4, 0 })
            foreach (int side in new[] { 64, 513 })
            {
                var blocks = new BlockLayout(odd, side, 1);
                var sums = new Layer<int>(odd);
                var visits = new Layer<int>(odd);
                GenerationScheduler.Run([new GenerationStep("neighbors", [], blocks.Count, (i, _) =>
            {
                var b = blocks[i];
                for (int y = b.Top; y < b.Bottom; y++)
                for (int x = b.Left; x < b.Right; x++)
                {
                    visits[x,y]++;
                    for (int yy = Math.Max(y-1,b.ReadTop); yy <= Math.Min(y+1,b.ReadBottom-1); yy++)
                    for (int xx = Math.Max(x-1,b.ReadLeft); xx <= Math.Min(x+1,b.ReadRight-1); xx++)
                        sums[x,y] += xx + 513 * yy + 1;
                }
            })], threads);
                for (int y = 0; y < 257; y++)
                    for (int x = 0; x < 513; x++)
                    {
                        int expected = 0;
                        for (int j = y - 1; j <= y + 1; j++)
                            for (int i = x - 1; i <= x + 1; i++)
                                if ((uint)i < 513 && (uint)j < 257)
                                    expected += i + j * 513 + 1;
                        Check(visits[x, y] == 1 && sums[x, y] == expected, "MG-012 margins");
                    }
            }
        Reject<ArgumentException>(() => _ = new BlockLayout(odd, 0), "MG-012 size");
        Reject<ArgumentException>(() => _ = new BlockLayout(odd, 1, -1), "MG-012 margin");
        Reject<ArgumentException>(() => _ = new BlockLayout(odd, 513)[1], "MG-012 index");
    }
}
