using MapGenerator.Core;
using static Assertions;

internal static class SchedulerChecks
{
    internal static void Run()
    {
        using var release = new ManualResetEventSlim();
        using var entered = new CountdownEvent(2);
        int active = 0, finished = 0, dependent = 0;
        var first = new GenerationStep("a", [], 6, (_, token) =>
        {
            Check(Interlocked.Increment(ref active) <= 2, "MG-011 cap");
            if (!release.IsSet)
                entered.Signal();
            release.Wait(token);
            Interlocked.Decrement(ref active);
            Interlocked.Increment(ref finished);
        });
        var last = new GenerationStep("b", ["a"], 1, (_, _) =>
        {
            Check(finished == 6, "MG-011 dependencies");
            dependent++;
        });
        var work = Task.Run(() => GenerationScheduler.Run([last, first], 2));
        try
        {
            Check(entered.Wait(TimeSpan.FromSeconds(10)) && dependent == 0, "MG-011 blocked");
        }
        finally { release.Set(); }
        work.GetAwaiter().GetResult();
        Check(dependent == 1, "MG-011 completion");
        Reject<ArgumentException>(() => GenerationScheduler.Run([last, first with { Dependencies = ["b"] }]), "MG-011 cycle");
        Reject<ArgumentException>(() => GenerationScheduler.Run([last]), "MG-011 missing");
        Reject<ArgumentException>(() => GenerationScheduler.Run([first, first]), "MG-011 duplicate");
        Reject<ArgumentException>(() => GenerationScheduler.Run([first], -1), "MG-011 threads");
        Reject<ArgumentException>(() => GenerationScheduler.Run([first with { Count = 0 }]), "MG-011 count");
        Reject<OperationCanceledException>(() => GenerationScheduler.Run([first], 1, new(true)), "MG-011 cancellation");
    }
}
