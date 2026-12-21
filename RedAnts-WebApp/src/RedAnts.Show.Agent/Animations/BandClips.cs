using System.Security.Cryptography;
using SkiaSharp;
using RedAnts.Show.Agent.Cloud;

namespace RedAnts.Show.Agent.Animations;

// A clip may be delivered as the unrolled band, the long strip the hall sees. The hall's system
// wants it cut into stacked segments, and rearranging every frame while it plays would put work
// into the one moment that must not stutter. So it is rearranged once, right after it arrives,
// and what plays later is an ordinary clip in the shape the hall expects.
public sealed class BandClips(
    PayloadStore payload,
    LedMediaFiles media,
    ILogger<BandClips> log) : BackgroundService
{
    static readonly TimeSpan Idle = TimeSpan.FromMinutes(10);

    readonly SemaphoreSlim _one = new(1, 1);

    TaskCompletionSource _wake = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public static string Folder => Path.Combine(AgentConfig.DataDir, "bande");

    public async Task<string> CutAsync(LedMediumPayload medium, CancellationToken stop)
    {
        var source = await media.LocalAsync(medium, stop);
        var cut = PathOf(source, payload.Hall.Devices.BandStrips);
        if (File.Exists(cut)) return cut;
        await _one.WaitAsync(stop);
        try
        {
            if (!File.Exists(cut)) Rearrange(medium.Name, source, cut, payload.Hall.Devices.BandStrips);
        }
        finally { _one.Release(); }
        return cut;
    }

    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        payload.Changed += Wake;
        try
        {
            while (!stop.IsCancellationRequested)
            {
                try { await SyncAsync(stop); }
                catch (OperationCanceledException) { break; }
                catch (Exception e) { log.LogDebug("Bandenclips: {Message}", e.Message); }
                try { await _wake.Task.WaitAsync(Idle, stop); }
                catch (TimeoutException) { }
                catch (OperationCanceledException) { break; }
                _wake = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            }
        }
        finally { payload.Changed -= Wake; }
    }

    void Wake() => _wake.TrySetResult();

    async Task SyncAsync(CancellationToken stop)
    {
        var devices = payload.Hall.Devices;
        var wanted = new List<string>();
        foreach (var medium in payload.Media.Where(m => m.IsClip && m.Measures(devices.BandLength, devices.BandHeight)))
        {
            try { wanted.Add(await CutAsync(medium, stop)); }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.LogWarning("Bandenclip {Name} liess sich nicht schneiden: {Message}", medium.Name, e.Message);
            }
        }
        Prune(wanted);
    }

    static void Prune(IReadOnlyCollection<string> keep)
    {
        if (!Directory.Exists(Folder)) return;
        foreach (var file in Directory.GetFiles(Folder, "*.mp4").Where(f => !keep.Contains(f, StringComparer.OrdinalIgnoreCase)))
        {
            try { File.Delete(file); }
            catch (IOException) { }
        }
    }

    unsafe void Rearrange(string name, string source, string target, int strips)
    {
        if (!OperatingSystem.IsWindows())
            throw new InvalidOperationException("Bandenclips lassen sich nur unter Windows schneiden");
        using var reader = new ClipReader(source);
        var (width, height) = BandStrips.PackedSize(reader.Width, reader.Height, strips);
        if (width % 2 != 0 || height % 2 != 0)
            throw new InvalidOperationException(
                $"{reader.Width} × {reader.Height} in {strips} Segmente ergibt {width} × {height}; beide Masse müssen gerade sein");
        log.LogInformation("Bandenclip {Name} wird in {Strips} Segmente geschnitten", name, strips);
        Directory.CreateDirectory(Folder);
        var part = target + ".part";
        var frame = new byte[reader.FrameBytes];
        var unrolled = new byte[reader.Width * reader.Height * 4];
        var info = new SKImageInfo(reader.Width, reader.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
        var frames = 0;
        fixed (byte* pixels = unrolled)
        {
            using var picture = new SKBitmap();
            if (!picture.InstallPixels(info, (IntPtr)pixels, info.RowBytes))
                throw new InvalidOperationException("Das Bild liess sich nicht einrichten");
            using var writer = new ClipWriter(part, width, height, Math.Max(1, reader.RateN / Math.Max(1, reader.RateD)));
            while (reader.Read(frame))
            {
                Nv12Pixels.ToBgra(frame, pixels, reader.Width, reader.Height);
                using var cut = BandStrips.Pack(picture, strips);
                writer.Write(cut.Bytes);
                frames++;
            }
        }
        File.Move(part, target, overwrite: true);
        log.LogInformation("Bandenclip {Name} liegt als {Width} × {Height} bereit, {Frames} Bilder", name, width, height, frames);
    }

    static string PathOf(string source, int strips) =>
        Path.Combine(Folder, Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(source)))[..24] + $"-{strips}.mp4");
}
