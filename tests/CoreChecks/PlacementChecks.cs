using MapGenerator.Core;
using static Assertions;

internal static class PlacementChecks
{
    internal static void Run()
    {
        MG_015();
        MG_016();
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

    private static void MG_016()
    {
        var filter = new SiteFilter(new Grid(6,5), (x,y) => (x,y) switch
        {
            (4,3) => SiteIssue.Water, (5,0) => SiteIssue.Slope, _ => SiteIssue.None
        });
        var area = new TileArea(2,1,3,3);
        Check(filter.Test(area) == SiteIssue.Water, "MG-016 bay corner");
        Check(filter.Test(new(5,0,1,1)) == SiteIssue.Slope, "MG-016 slope");
        Check(filter.Test(new(-1,0,1,1)) == SiteIssue.Outside, "MG-016 outside");
        Check(filter.Test(new(0,0,4,5)) == SiteIssue.None, "MG-016 dry");
        var shape = new Layer<byte>(new Grid(3,3));
        Reject<ArgumentException>(() => filter.Test(area,shape), "MG-016 empty");
        Reject<ArgumentException>(() => filter.Test(new(0,0,2,2),shape), "MG-016 mismatch");
        for (int i = 0; i < 8; i++) shape[i%3,i/3] = 1;
        Check(filter.Test(area,shape) == SiteIssue.None, "MG-016 notch");
        shape[2,2] = 1;
        Check(filter.Test(area,shape) == SiteIssue.Water, "MG-016 filled");
    }
}
