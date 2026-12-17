using MapGenerator.Core;
using static Assertions;

internal static class PlacementChecks
{
    internal static void Run()
    {
        MG_015();
    }

    private static void MG_015()
    {
        for (int bits = 0; bits < 64; bits++)
        {
            var mask = new Layer<byte>(new Grid(3, 2));
            var obstacles = new List<(int x, int y)>();
            for (int i = 0; i < 6; i++)
                if ((bits & (1 << i)) != 0)
                {
                    mask[i%3,i/3] = 2;
                    obstacles.Add((i%3,i/3));
                }
            var index = new ObstacleIndex(mask);
            for (int y = 0; y < 2; y++)
            for (int x = 0; x < 3; x++)
            {
                int distance = obstacles.Select(p => Math.Abs(x-p.x)+Math.Abs(y-p.y)).DefaultIfEmpty(int.MaxValue).Min();
                Check(index.Distance(x,y) == distance, "MG-015 distance");
                for (int r = x+1; r <= 3; r++)
                for (int b = y+1; b <= 2; b++)
                    Check(index.Count(new(x,y,r-x,b-y)) == obstacles.Count(p =>
                        p.x >= x && p.x < r && p.y >= y && p.y < b), "MG-015 sum");
            }
            Reject<ArgumentException>(() => index.Count(new(1,1,int.MaxValue,1)), "MG-015 overflow");
        }
    }
}
