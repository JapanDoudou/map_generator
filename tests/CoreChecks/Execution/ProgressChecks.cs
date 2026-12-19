using MapGenerator.Core;
using static Assertions;

internal static class ProgressChecks
{
    internal static void Run()
    {
        using var cancellation = new CancellationTokenSource();
        using var paused = new ManualResetEventSlim();
        var blocked = Task.Run(() => SampleMap.Create(threads: 1, token: cancellation.Token, progress: percent =>
        {
            if (percent is > 0 and < 100)
            {
                paused.Set();
                cancellation.Token.WaitHandle.WaitOne();
                cancellation.Token.ThrowIfCancellationRequested();
            }
        }));
        try
        { Check(paused.Wait(TimeSpan.FromSeconds(10)), "MG-014 progress"); }
        finally { cancellation.Cancel(); }
        Reject<OperationCanceledException>(() => blocked.GetAwaiter().GetResult(), "MG-014 blocked cancellation");
        var updates = new List<int>();
        SampleMap.Create(threads: 4, progress: updates.Add);
        Check(updates.Count > 2 && updates[0] == 0 && updates[^1] == 100 &&
            updates.SequenceEqual(updates.Distinct().Order()), "MG-014 monotonic");
    }
}
