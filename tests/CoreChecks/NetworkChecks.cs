using MapGenerator.Core;
using static Assertions;

internal static class NetworkChecks
{
    internal static void Run()
    {
        MG_025();
        MG_026();
        MG_027();
        MG_028();
        MG_029();
        MG_030();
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

    private static void MG_026()
    {
        RoadPair Edge(int a,int b,int cost) => new(a,b,new(Access(a,0),Access(b,0),new([],cost,[])));
        var edges = new[]{Edge(0,2,10),Edge(1,2,5),Edge(0,1,3),new RoadPair(2,3,null)};
        var tree = Kruskal.Select(4,edges);
        Check(tree.Links.Select(p=>p.Route!.Cost).SequenceEqual(new double[]{3,5}), "MG-026 tree");
        Check(tree.Groups.Count==2 && tree.Groups[1].SequenceEqual(new[]{3}), "MG-026 isolated");
        Check(Kruskal.Select(4,edges.Reverse()).Links.SequenceEqual(tree.Links), "MG-026 order");
        Reject<ArgumentOutOfRangeException>(() => Kruskal.Select(2,edges), "MG-026 bad id");
    }

    private static void MG_027()
    {
        RoadPair Edge(int a,int b,int cost) => new(a,b,new(Access(a,0),Access(b,0),new([],cost,[])));
        RoadPair[] triangle = [Edge(0,1,4),Edge(1,2,5),Edge(0,2,6)];
        var tree = Kruskal.Select(3,triangle);
        Check(NetworkLoops.Add(tree,triangle,1.5).Count==3 &&
            NetworkLoops.Add(tree,triangle,1.51).Count==2, "MG-027 loop threshold");
        var grid = new RoadGrid(new(11,7),(_,_)=>new());
        var main = new RoadLine(RoadKind.Main,1,RoadSearch.Find(grid,new(0,1),new(10,1))!);
        foreach (var kind in new[]{RoadKind.Secondary,RoadKind.Track,RoadKind.Trail})
        {
            var spur = RoadJunction.Attach(grid,[Access(5,6)],[main],kind,new())!;
            Check(spur.Kind==kind && spur.Path.Axis[^1]==new RoadPoint(5,1) &&
                spur.Path.Axis.Intersect(main.Path.Axis).Count()==1,"MG-027 junction");
        }
        Check(RoadJunction.Attach(grid,[Access(1,1)],[],RoadKind.Track,new())==null,"MG-027 empty");
    }

    private static void MG_028()
    {
        var grid = new RoadGrid(new(9,5),(x,y)=>new(Reserved:x==3));
        RoadAccess[][] sites = [[Access(0,1)],[Access(1,2)],[Access(6,2)]];
        var failed = NetworkRecovery.Find(_=>grid,sites,[],new());
        Check(failed.Forest.Groups.Count==2 && failed.Forest.Groups[1].Single()==2, "MG-028 isolated");
        var moved = NetworkRecovery.Find(_=>grid,sites,[new(2,[Access(3,3),Access(2,2)])],new());
        Check(moved.Forest.Groups.Count==1 && moved.Forest.Links.Any(e=>e.Route!.To.Point==new RoadPoint(2,2)),
            "MG-028 retry gates");
        Check(sites[2].Single().Point.X==6 && moved.Choices[2]==1, "MG-028 immutable");
        Reject<ArgumentOutOfRangeException>(()=>NetworkRecovery.Find(_=>grid,sites,[],new(),0), "MG-028 bound");
    }

    private static void MG_029()
    {
        var grid = new RoadGrid(new(102,5),(_,_)=>new());
        var line = new RoadLine(RoadKind.Main,3,RoadSearch.Find(grid,new(1,2),new(100,2))!);
        var branch = new RoadLine(RoadKind.Track,1,RoadSearch.Find(grid,new(50,0),new(50,2))!);
        foreach (int rate in new[]{0,20,100})
        {
            var wear = RoadWear.Apply(grid,[line],rate,42);
            Check(wear.Changed.Count==rate && wear.Total==100, "MG-029 exact");
            Check(wear.Changed.SetEquals(RoadWear.Apply(grid,[line],rate,42).Changed), "MG-029 seed");
        }
        Check(RoadWear.Apply(grid,[line,branch],100,1).Changed.Count==102,"MG-029 junction");
        Check(RoadWear.Apply(grid,[line],50,1,WearBasis.Surface).Changed.Count==153,"MG-029 surface");
        var wet = new RoadGrid(new(5,1),(x,y)=>new(x==2?Ground.River:Ground.Land,Depth:2));
        var bridge = new RoadLine(RoadKind.Main,1,RoadSearch.Find(wet,new(0,0),new(4,0),crossings:new(1,0,0))!);
        var result = RoadWear.Apply(wet,[bridge],80,0);
        Check(result.Changed.Count==4 && !result.Changed.Contains(new(2,0)), "MG-029 protected");
        Reject<InvalidOperationException>(()=>RoadWear.Apply(wet,[bridge],100,0),"MG-029 impossible");
        Reject<ArgumentOutOfRangeException>(()=>RoadWear.Apply(grid,[line],101,0),"MG-029 rate");
    }

    private static void MG_030()
    {
        var network = SampleNetwork.Build(SampleMap.Create());
        Check(network.Plan.Candidates.Count==3 && network.Plan.Forest.Links.Count==2,"MG-030 graph");
        var cells = network.Cells.Keys.ToHashSet();
        var seen = new HashSet<RoadPoint>();
        var queue = new Queue<RoadPoint>();
        queue.Enqueue(new(131,220));
        while (queue.TryDequeue(out var p))
        {
            if (!cells.Contains(p) || !seen.Add(p)) continue;
            for (int dy=-1; dy<=1; dy++)
            for (int dx=-1; dx<=1; dx++)
                queue.Enqueue(new(p.X+dx,p.Y+dy));
        }
        Check(new RoadPoint[]{new(131,220),new(358,222),new(135,333),new(404,322)}.All(seen.Contains)
            && network.Wear.Changed.Count>0 && network.Wear.Changed.All(seen.Contains), "MG-030 four sites");
    }
}
