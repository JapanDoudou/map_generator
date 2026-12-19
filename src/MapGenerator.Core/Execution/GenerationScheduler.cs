using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MapGenerator.Core;

public sealed record GenerationStep(string Name, string[] Dependencies, int Count,
    Action<int, CancellationToken> Execute);

public static class GenerationScheduler
{
    public static void Run(IEnumerable<GenerationStep> steps, int threads = 0, CancellationToken token = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(threads);
        token.ThrowIfCancellationRequested();
        var options = new ParallelOptions
        {
            MaxDegreeOfParallelism = threads == 0 ? Environment.ProcessorCount : threads,
            CancellationToken = token
        };
        foreach (var level in Plan(steps))
        {
            var jobs = level.SelectMany(step => Enumerable.Range(0, step.Count).Select(i => (step, i)));
            Parallel.ForEach(jobs, options, job => job.step.Execute(job.i, token));
        }
    }

    // Validate the entire graph before any step can publish side effects.
    private static List<GenerationStep[]> Plan(IEnumerable<GenerationStep> steps)
    {
        var pending = steps.ToDictionary(step => step.Name);
        foreach (var step in pending.Values)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(step.Name);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(step.Count);
            foreach (string dependency in step.Dependencies)
                if (!pending.ContainsKey(dependency))
                    throw new ArgumentException($"{step.Name}: missing dependency {dependency}");
        }

        var levels = new List<GenerationStep[]>();
        while (pending.Count > 0)
        {
            var ready = pending.Values.Where(s => !s.Dependencies.Any(pending.ContainsKey)).ToArray();
            if (ready.Length == 0)
                throw new ArgumentException($"Dependency cycle blocks {string.Join(", ", pending.Keys)}");
            levels.Add(ready);
            foreach (var step in ready)
                pending.Remove(step.Name);
        }
        return levels;
    }
}
