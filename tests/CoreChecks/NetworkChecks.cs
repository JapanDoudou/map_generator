using MapGenerator.Core;
using static Assertions;

internal static class NetworkChecks
{
    internal static void Run()
    {
        MG_025();
    }

    private static RoadAccess Access(int x,int y) => new(new(x,y,Heading.East,1),0);

    private static void MG_025()
    {
        var grid = new RoadGrid(new(11,7), (x,y) => new(Reserved:x==3));
        RoadAccess[][] sites = [[Access(2,1)],[Access(4,1)],[Access(1,6)],[Access(5,6)]];
        foreach (int threads in new[]{1,2,4,0})
        {
            var pairs = PairSearch.Evaluate(grid,sites,new(Threads:threads,Neighbors:1));
            Check(pairs.Count==6 && pairs.Count(p=>p.Route!=null)==2, "MG-025 expand");
            Check(pairs[0].Route==null && Math.Abs(pairs[1].Route!.Cost-4-Math.Sqrt(2))<1e-8 &&
                pairs[1].Route!.Cost==pairs[4].Route!.Cost, "MG-025 stable");
        }
        Reject<OperationCanceledException>(() => PairSearch.Evaluate(grid,sites,new(),new(true)), "MG-025 cancel");
    }
}
