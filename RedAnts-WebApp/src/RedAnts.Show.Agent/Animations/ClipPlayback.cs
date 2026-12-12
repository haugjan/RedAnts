using System.Collections.Concurrent;
using System.Runtime.Versioning;

namespace RedAnts.Show.Agent.Animations;

[SupportedOSPlatform("windows")]
internal sealed class ClipPlayback
{
    const int Prebuffer = 50;
    const int Capacity = 60;

    readonly BlockingCollection<NdiFrame> frames = new(Capacity);
    readonly ConcurrentBag<byte[]> spare = [];
    readonly CancellationTokenSource cancel = new();
    readonly TaskCompletionSource ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    readonly TaskCompletionSource finished = new(TaskCreationOptions.RunContinuationsAsynchronously);
    Exception? failure;
    readonly int signalWidth;
    readonly int signalHeight;

    public ClipPlayback(string path, int signalWidth, int signalHeight)
    {
        Path = path;
        this.signalWidth = signalWidth;
        this.signalHeight = signalHeight;
        Task.Factory.StartNew(Decode, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
    }

    public string Path { get; }

    public int RateN { get; private set; } = 50;

    public int RateD { get; private set; } = 1;

    public NdiFrame? First { get; private set; }

    public Task Ready => ready.Task;

    public Task Finished => finished.Task;

    void Decode()
    {
        try
        {
            using var reader = new ClipReader(Path, signalWidth, signalHeight);
            RateN = reader.RateN;
            RateD = reader.RateD;
            var produced = 0;
            var height = Math.Max(reader.Height, signalHeight);
            var bytes = reader.Width * height * 3 / 2;
            var decoded = height == reader.Height ? null : new byte[reader.FrameBytes];
            while (!cancel.IsCancellationRequested)
            {
                var data = spare.TryTake(out var reused) && reused.Length == bytes ? reused : Nv12Pixels.Black(reader.Width, height);
                if (decoded is null ? !reader.Read(data) : !reader.Read(decoded)) break;
                if (decoded is not null) Nv12Pixels.PlaceOnTop(decoded, reader.Height, data, height, reader.Width);
                var frame = new NdiFrame(data, reader.Width, height);
                if (produced == 0) First = frame.Copy();
                frames.Add(frame, cancel.Token);
                if (++produced == Prebuffer) ready.TrySetResult();
            }
            if (produced == 0 && !cancel.IsCancellationRequested) throw new InvalidDataException($"{System.IO.Path.GetFileName(Path)} enthält keine Bilder");
            ready.TrySetResult();
        }
        catch (OperationCanceledException)
        {
            ready.TrySetResult();
        }
        catch (Exception e)
        {
            failure = e;
            ready.TrySetException(e);
        }
        finally
        {
            frames.CompleteAdding();
        }
    }

    public bool TryNext(out NdiFrame frame) => frames.TryTake(out frame!, Timeout.Infinite, cancel.Token);

    public void Return(NdiFrame frame) => spare.Add(frame.Data);

    public void Stop()
    {
        try
        {
            cancel.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }
    }

    public void Complete(Exception? error)
    {
        if ((error ?? failure) is { } fault) finished.TrySetException(fault);
        else finished.TrySetResult();
    }

    public void Discard()
    {
        Stop();
        Complete(null);
    }
}
