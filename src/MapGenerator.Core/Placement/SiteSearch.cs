using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace MapGenerator.Core;

public enum SearchStatus { Complete, Limit, Exhausted }

public sealed record SearchResult(SearchStatus Status, int Requested, int BestCount, int Attempts,
    IReadOnlyList<ScoredSite> Sites);

public static class SiteSearch
{
    // One attempt per compatibility check. Backtrack iteratively to bound stack usage.
    public static SearchResult Find(IEnumerable<ScoredSite> candidates, int count, int gap, int limit,
        CancellationToken token = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfNegative(gap);
        token.ThrowIfCancellationRequested();
        var ordered = SiteRanking.Ordered(candidates).ToArray();
        var chosen = new List<ScoredSite>();
        var resume = new Stack<int>();
        int next = 0, attempts = 0, best = 0;
        while (chosen.Count < count)
        {
            token.ThrowIfCancellationRequested();
            if (next == ordered.Length)
            {
                if (best == ordered.Length || !resume.TryPop(out next))
                    return new(SearchStatus.Exhausted, count, best, attempts, []);
                chosen.RemoveAt(chosen.Count - 1);
                continue;
            }
            if (attempts == limit)
                return new(SearchStatus.Limit, count, best, attempts, []);
            attempts++;
            var candidate = ordered[next++];
            if (!SiteRanking.CanAdd(chosen, candidate, gap))
                continue;
            chosen.Add(candidate);
            resume.Push(next);
            best = Math.Max(best, chosen.Count);
        }
        return new(SearchStatus.Complete, count, best, attempts, chosen.AsReadOnly());
    }
}
