using System;
using System.Threading;
using System.Threading.Tasks;
using MapGenerator.Core;

namespace MapGenerator.Editor;

// A calculation owns its token until all workers have stopped, even after scene exit.
internal sealed class MapCalculation : IDisposable
{
    private readonly CancellationTokenSource cancellation = new();
    private int percent;
    public int Percent => Volatile.Read(ref percent);
    public bool Cancelled => cancellation.IsCancellationRequested;
    public Task<(SampleMap Map, PlacementStudy Study, SampleNetwork Network)> Result { get; }

    public MapCalculation()
    {
        var token = cancellation.Token;
        Result = Task.Run(() =>
        {
            var map = SampleMap.Create(token: token, progress: value => Volatile.Write(ref percent, value * 9 / 10));
            var study = PlacementStudy.Build(map, token: token);
            Volatile.Write(ref percent, 95);
            var network = SampleNetwork.Build(map, study, token);
            return (network.Map, study, network);
        }, token);
    }

    public void Cancel() => cancellation.Cancel();

    public void Dispose()
    {
        Cancel();
        _ = Result.ContinueWith(task =>
        {
            if (task.Exception != null)
                Console.Error.WriteLine(task.Exception);
            cancellation.Dispose();
        }, TaskScheduler.Default);
    }
}
