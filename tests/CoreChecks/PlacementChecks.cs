using MapGenerator.Core;
using static Assertions;

internal static class PlacementChecks
{
    internal static void Run()
    {
        MG_015();
        MG_016();
        MG_017();
        MG_018();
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

    private static void MG_017()
    {
        var best = new ScoredSite(new(2,2,4,3), 10);
        var tied = new ScoredSite(new(8,2,4,3), 10);
        var far = new ScoredSite(new(10,9,2,2), 8);
        ScoredSite[] choices = [far, tied, new(new(1,2,3,3),9), new(new(7,2,2,2),9), best];
        var selected = SiteRanking.Reserve(choices, 3, 2);
        Check(selected.SequenceEqual(new[] {best,tied,far}), "MG-017 order and spacing");
        Check(selected.SequenceEqual(SiteRanking.Reserve(choices.Reverse(), 3, 2)), "MG-017 permutation");
        Check(SiteRanking.Reserve([best,best], 2, 0).Count == 1, "MG-017 overlap");
        Check(SiteRanking.Reserve([best,tied], 2, 3).Count == 1, "MG-017 gap");
        Check(SiteRanking.Reserve(choices, 0, 0).Count == 0, "MG-017 zero");
        Reject<ArgumentException>(() => SiteRanking.Reserve(choices, 1, -1), "MG-017 negative spacing");
    }

    private static void MG_018()
    {
        var filter = new SiteFilter(new Grid(13,13), (x,y) => (x,y) switch
        {
            (6,1) => SiteIssue.Ridge, (8,6) => SiteIssue.Reserved,
            (2,7) => SiteIssue.Water, _ => SiteIssue.None
        });
        var site = new TileArea(3,3,7,7);
        Check(GateFinder.Find(filter,site,2,1).Count > 0, "MG-018 even width");
        var gates = GateFinder.Find(filter,site,3,2);
        Check(gates.SequenceEqual(new[] { new Gate(6,9,Heading.South,3) }), "MG-018 south only");
        Check(GateFinder.Find(filter,site,1,2).Any(g => g.Direction == Heading.West), "MG-018 side clearance");
        Check(GateFinder.Find(filter,site,3,1).Any(g => g.Direction == Heading.North), "MG-018 depth");
        Check(GateFinder.Find(filter,new(0,0,13,13),1,1).Count == 0, "MG-018 borders");
        Reject<ArgumentException>(() => GateFinder.Find(filter,site,0,1), "MG-018 zero width");
        Reject<ArgumentException>(() => GateFinder.Find(filter,site,1,0), "MG-018 depth zero");
    }
}
