using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace RedAnts.Show.Agent.Animations;

public sealed class NdiOutput : IAsyncDisposable
{
    const int IdleRate = 5;

    public int SignalWidth { get; }

    public int SignalHeight { get; }

    readonly ILogger log;
    readonly IntPtr name;
    readonly IntPtr sender;
    readonly Lock gate = new();
    readonly AutoResetEvent wake = new(false);
    readonly Thread loop;
    volatile bool closing;
    NdiFrame still;
    long generation;
    ClipPlayback? prepared;
    ClipPlayback? queued;
    ClipPlayback? playing;

    [SupportedOSPlatform("windows")]
    NdiOutput(string sourceName, IntPtr name, IntPtr sender, int width, int signalHeight, ILogger log)
    {
        SourceName = sourceName;
        this.name = name;
        this.sender = sender;
        this.log = log;
        SignalWidth = width;
        SignalHeight = signalHeight;
        still = NdiFrame.Black(width, signalHeight);
        loop = new Thread(Run) { IsBackground = true, Name = "NDI " + sourceName, Priority = ThreadPriority.AboveNormal };
        loop.Start();
    }

    public string SourceName { get; }

    public static NdiOutput? TryOpen(string machine, string source, int width, int signalHeight, ILogger log)
    {
        if (!OperatingSystem.IsWindows())
        {
            log.LogInformation("NDI: Animationen laufen nur unter Windows");
            return null;
        }
        if (NdiLibrary.Load(machine, log) is { } fault)
        {
            log.LogWarning("NDI: {Fault}", fault);
            return null;
        }
        var name = Marshal.StringToCoTaskMemUTF8(source);
        var sender = NdiLibrary.CreateSender(name);
        if (sender == IntPtr.Zero)
        {
            Marshal.FreeCoTaskMem(name);
            log.LogWarning("NDI: Quelle {Source} lässt sich nicht anlegen", source);
            return null;
        }
        var sourceName = $"{NdiLibrary.Machine} ({source})";
        log.LogInformation("NDI: sendet als {Source}", sourceName);
        return new NdiOutput(sourceName, name, sender, width, signalHeight, log);
    }

    // Ein Clip, der nur den Screen beschreibt, geht in seinen eigenen Massen hinaus. Die
    // Halle legt bei der Playlist ohne Bande das ganze NDI-Bild auf den Screen; ein Bild in
    // Hallengroesse staende dort winzig in der Ecke. Nur was die Bande mitbringt, wird auf die
    // Masse der ganzen Flaeche gebracht.
    public async Task PrepareAsync(string clipPath, CancellationToken stop) => await PrepareAsync(clipPath, true, stop);

    public async Task PrepareAsync(string clipPath, bool whole, CancellationToken stop)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException();
        var path = Path.GetFullPath(clipPath);
        ClipPlayback clip;
        long ticket;
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(closing, this);
            if (prepared is null || prepared.Path != path)
            {
                prepared?.Discard();
                prepared = new ClipPlayback(path, whole ? SignalWidth : 0, whole ? SignalHeight : 0);
            }
            clip = prepared;
            ticket = ++generation;
        }
        await AwaitReady(clip, stop);
        lock (gate)
        {
            if (generation == ticket && clip.First is { } first) still = first;
        }
        wake.Set();
    }

    public async Task PlayAsync(string clipPath, CancellationToken stop) => await PlayAsync(clipPath, true, stop);

    public async Task PlayAsync(string clipPath, bool whole, CancellationToken stop)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException();
        var path = Path.GetFullPath(clipPath);
        ClipPlayback clip;
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(closing, this);
            if (prepared?.Path == path)
            {
                clip = prepared;
                prepared = null;
            }
            else
            {
                clip = new ClipPlayback(path, whole ? SignalWidth : 0, whole ? SignalHeight : 0);
            }
            queued?.Discard();
            queued = clip;
            playing?.Stop();
            generation++;
        }
        wake.Set();
        await using (stop.Register(clip.Stop))
            await clip.Finished;
        stop.ThrowIfCancellationRequested();
    }

    // Holds one picture on the output until the next clip, picture or clear.
    NdiFrame OnSignal(NdiFrame frame)
    {
        // Ein Bild, das nicht so breit ist wie das Signal, gehoert nur auf den Screen und geht
        // unveraendert hinaus; aufzufuellen hiesse, es in eine Flaeche zu legen, die die Halle
        // dann ganz auf den Screen zieht.
        if (frame.Width != SignalWidth) return frame;
        if (frame.Height >= SignalHeight) return frame;
        var data = Nv12Pixels.Black(frame.Width, SignalHeight);
        Nv12Pixels.PlaceOnTop(frame.Data, frame.Height, data, SignalHeight, frame.Width);
        return new NdiFrame(data, frame.Width, SignalHeight);
    }

    internal void ShowStill(NdiFrame frame)
    {
        if (!OperatingSystem.IsWindows()) return;
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(closing, this);
            generation++;
            still = OnSignal(frame);
            queued?.Discard();
            queued = null;
            playing?.Stop();
        }
        wake.Set();
    }

    public void Clear()
    {
        if (!OperatingSystem.IsWindows()) return;
        lock (gate)
        {
            generation++;
            still = NdiFrame.Black(still.Width, still.Height);
            queued?.Discard();
            queued = null;
            playing?.Stop();
        }
        wake.Set();
    }

    [SupportedOSPlatform("windows")]
    async Task AwaitReady(ClipPlayback clip, CancellationToken stop)
    {
        try
        {
            await clip.Ready.WaitAsync(stop);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            lock (gate)
            {
                if (prepared == clip) prepared = null;
            }
            log.LogWarning("NDI: {Clip} lässt sich nicht abspielen: {Fault}", Path.GetFileName(clip.Path), e.Message);
            throw;
        }
    }

    [SupportedOSPlatform("windows")]
    void Run()
    {
        while (!closing)
        {
            ClipPlayback? next;
            NdiFrame frame;
            long ticket;
            lock (gate)
            {
                next = queued;
                queued = null;
                playing = next;
                frame = still;
                ticket = generation;
            }
            if (next is not null)
            {
                Play(next, ticket);
                continue;
            }
            NdiLibrary.Send(sender, frame, IdleRate, 1);
            wake.WaitOne(1000 / IdleRate);
        }
    }

    [SupportedOSPlatform("windows")]
    void Play(ClipPlayback clip, long ticket)
    {
        NdiFrame? last = null;
        Exception? error = null;
        try
        {
            while (!closing && clip.TryNext(out var frame))
            {
                NdiLibrary.Send(sender, frame, clip.RateN, clip.RateD);
                if (last is not null) clip.Return(last);
                last = frame;
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception e)
        {
            error = e;
            log.LogWarning("NDI: Abspielen von {Clip} abgebrochen: {Fault}", Path.GetFileName(clip.Path), e.Message);
        }
        lock (gate)
        {
            if (last is not null && generation == ticket) still = last;
            playing = null;
        }
        clip.Complete(error);
    }

    public async ValueTask DisposeAsync()
    {
        if (!OperatingSystem.IsWindows()) return;
        lock (gate)
        {
            if (closing) return;
            closing = true;
            queued?.Discard();
            queued = null;
            prepared?.Discard();
            prepared = null;
            playing?.Stop();
        }
        wake.Set();
        await Task.Run(loop.Join);
        NdiLibrary.DestroySender(sender);
        Marshal.FreeCoTaskMem(name);
        wake.Dispose();
    }
}
