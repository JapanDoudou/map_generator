using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace MapGenerator.Core;

public sealed record AlternateSite(int Site, RoadAccess[] Accesses);
public sealed record NetworkPlan(int[] Choices, IReadOnlyList<RoadPair> Candidates,
    RoadForest Forest, bool LimitReached = false);

public static class NetworkRecovery
{
    // Choice 0 is the original site. The caller rebuilds reservations for each arrangement.
    public static NetworkPlan Find(Func<IReadOnlyList<int>, RoadGrid> buildGrid, RoadAccess[][] sites,
        IReadOnlyList<AlternateSite> alternatives, NetworkOptions options, int limit = 64,
        CancellationToken token = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);
        var variants = sites.Select(accesses => new List<RoadAccess[]> { accesses }).ToArray();
        foreach (var other in alternatives)
        {
            if ((uint)other.Site >= sites.Length)
                throw new ArgumentOutOfRangeException(nameof(alternatives));
            variants[other.Site].Add(other.Accesses);
        }

        NetworkPlan? best = null;
        var choices = new int[sites.Length];
        for (int attempt = 0; attempt < limit; attempt++)
        {
            token.ThrowIfCancellationRequested();
            var active = variants.Select((list, i) => list[choices[i]]).ToArray();
            var grid = buildGrid(Array.AsReadOnly((int[])choices.Clone()));
            var pairs = PairSearch.Evaluate(grid, active, options, token);
            var tree = Kruskal.Select(sites.Length, pairs);
            if (best == null || tree.Groups.Count < best.Forest.Groups.Count)
                best = new((int[])choices.Clone(), pairs, tree);
            if (tree.Groups.Count <= 1)
                return best;

            int i = 0;
            while (i < choices.Length && ++choices[i] == variants[i].Count)
                choices[i++] = 0;
            if (i == choices.Length)
                return best;
        }
        return best! with { LimitReached = true };
    }
}
