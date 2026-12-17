using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace MapGenerator.Core;

public sealed record NetworkOptions(int Threads = 0, int Neighbors = int.MaxValue,
    int Width = 1, double Turn = 0, CrossingRules? Crossings = null);
public sealed record RoadPair(int A, int B, GateRoute? Route);

public static class PairSearch
{
    public static IReadOnlyList<RoadPair> Evaluate(RoadGrid grid, IReadOnlyList<RoadAccess[]> sites,
        NetworkOptions options, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(options.Neighbors);
        int n = sites.Count;
        var components = new Components(n);
        var results = new Dictionary<(int A,int B),RoadPair>();
        double Distance(int a,int b)
        {
            if (sites[a].Length==0 || sites[b].Length==0) return double.PositiveInfinity;
            var p = sites[a][0].Point;
            var q = sites[b][0].Point;
            double x = p.X-q.X, y = p.Y-q.Y;
            return x*x+y*y;
        }

        int[] ids = Enumerable.Range(0,n).ToArray();
        var neighbors = ids.Select(a => ids.Where(b => b!=a).OrderBy(b => Distance(a,b)).ToArray()).ToArray();
        for (int first=0; first<n-1 && components.Count>1;)
        {
            int last = first + Math.Min(options.Neighbors,n-1-first);
            var batch = ids.SelectMany(a => neighbors[a][first..last]
                    .Select(b => a<b ? (a,b) : (b,a)))
                .Distinct().Where(key => !results.ContainsKey(key)).ToArray();
            first = last;
            if (batch.Length==0) continue;
            var pairs = new RoadPair[batch.Length];
            void Compute(int i,CancellationToken ct)
            {
                var (a,b) = batch[i];
                pairs[i] = new(a,b,GateRouter.Connect(grid,sites[a],sites[b],options.Turn,ct,
                    options.Width,options.Crossings));
            }
            GenerationScheduler.Run([new("pairs",[],batch.Length,Compute)],options.Threads,token);
            foreach (var pair in pairs)
            {
                results.Add((pair.A,pair.B),pair);
                if (pair.Route!=null) components.Join(pair.A,pair.B);
            }
        }
        return results.Values.OrderBy(p=>p.A).ThenBy(p=>p.B).ToArray();
    }
}
