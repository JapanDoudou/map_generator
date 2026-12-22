using System;
using System.Threading;

namespace MapGenerator.Editor.Generation;

// One producer, one UI consumer. The producer cannot reuse the buffer until acknowledged.
internal sealed class LiveSession(CancellationToken token) : IDisposable
{
    private readonly SemaphoreSlim resume = new(0, 1);
    private byte[] buffer = [];
    private bool ready;
    private PreviewStage pending;

    internal void Publish(PreviewStage stage, ReadOnlySpan<byte> pixels)
    {
        token.ThrowIfCancellationRequested();
        if (pixels.Length != checked(stage.Width * stage.Height * 3))
            throw new ArgumentException("Invalid RGB preview.", nameof(pixels));
        if (buffer.Length != pixels.Length)
            buffer = new byte[pixels.Length];
        pixels.CopyTo(buffer);
        pending = stage;
        Volatile.Write(ref ready, true);
        resume.Wait(token);
    }

    internal bool TryRead(out PreviewStage stage, out byte[] colors)
    {
        if (!Volatile.Read(ref ready) || token.IsCancellationRequested)
        {
            stage = default;
            colors = [];
            return false;
        }
        stage = pending;
        colors = buffer;
        Volatile.Write(ref ready, false);
        return true;
    }

    internal void Advance() => resume.Release();
    public void Dispose() => resume.Dispose();
}
