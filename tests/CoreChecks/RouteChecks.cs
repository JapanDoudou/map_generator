using MapGenerator.Core;
using static Assertions;

internal static class RouteChecks
{
    internal static void Run()
    {
        MG_020();
    }

    private static void MG_020()
    {
        var costs = new RoadGrid(new Grid(7,1), (x,y) => x switch
        {
            1 => new(Forest:true),
            2 => new(Grade:0.5),
            3 => new(Grade:1.01),
            4 => new(Ground.Ridge),
            5 => new(Ground.River),
            6 => new(Reserved:true),
            _ => new()
        }, new RoadWeights(Base:2, Clearing:3, Slope:8, MaxGrade:1));
        Check(costs[0,0] == 2 && costs[1,0] == 5 && costs[2,0] == 4, "MG-020 costs");
        Check(Enumerable.Range(3,4).All(x => double.IsPositiveInfinity(costs[x,0])), "MG-020 blocked");
        Reject<ArgumentOutOfRangeException>(() => new RoadGrid(new Grid(1,1), (_,_) => new(), new(Base:-1)), "MG-020 negative");
    }
}
