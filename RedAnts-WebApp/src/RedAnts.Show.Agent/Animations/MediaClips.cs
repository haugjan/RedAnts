using System.Security.Cryptography;
using RedAnts.Show.Agent.Cloud;

namespace RedAnts.Show.Agent.Animations;

// An HTML medium is a page, not a file the wall can show: the browser plays it once into an MP4,
// which a button then starts as fast as any other clip. The name carries the page's content,
// so an edited page becomes a new clip and the old one is dropped.
public sealed class MediaClips(
    AgentConfig config,
    PayloadStore payload,
    LedMediaFiles media,
    ClipRenderer renderer,
    ILogger<MediaClips> log) : BackgroundService
{
    static readonly TimeSpan Idle = TimeSpan.FromMinutes(10);

    readonly SemaphoreSlim _one = new(1, 1);

    TaskCompletionSource _wake = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public static string Folder => Path.Combine(AgentConfig.DataDir, "pages");

    public async Task<string> ClipAsync(LedMediumPayload medium, CancellationToken stop)
    {
        var page = await media.LocalAsync(medium, stop);
        var clip = PathOf(page);
        if (File.Exists(clip)) return clip;
        await _one.WaitAsync(stop);
        try
        {
            if (!File.Exists(clip)) await RenderAsync(medium, page, clip, stop);
        }
        finally { _one.Release(); }
        return clip;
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
                catch (Exception e) { log.LogDebug("Seiten-Clips: {Message}", e.Message); }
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
        var pages = payload.Media.Where(medium => medium.IsHtml).ToList();
        if (pages.Count == 0) return;
        var wanted = new List<string>();
        foreach (var medium in pages)
        {
            try { wanted.Add(await ClipAsync(medium, stop)); }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.LogWarning("Seite {Name} wurde nicht zum Clip: {Message}", medium.Name, e.Message);
            }
        }
        Prune(wanted);
    }

    static void Prune(IReadOnlyCollection<string> keep)
    {
        if (!Directory.Exists(Folder)) return;
        var stale = Directory.GetFiles(Folder, "*.mp4")
            .Where(file => !file.EndsWith(".part.mp4", StringComparison.OrdinalIgnoreCase))
            .Where(file => !keep.Contains(file, StringComparer.OrdinalIgnoreCase));
        foreach (var file in stale)
        {
            try { File.Delete(file); }
            catch (IOException) { }
        }
    }

    async Task RenderAsync(LedMediumPayload medium, string page, string clip, CancellationToken stop)
    {
        if (!OperatingSystem.IsWindows())
            throw new InvalidOperationException("Seiten werden nur unter Windows zu Clips");
        if (HeadlessBrowser.Find() is not { } browser)
            throw new InvalidOperationException("kein Chrome oder Edge gefunden, um die Seite zu rendern");
        log.LogInformation("Seite {Name} wird zum Clip gerendert", medium.Name);
        await using var session = await HeadlessBrowser.StartAsync(browser, stop);
        await renderer.RenderPageAsync(session, $"{config.LocalBase}/media/{Path.GetFileName(page)}", clip, stop);
        log.LogInformation("Seite {Name} liegt als Clip bereit", medium.Name);
    }

    public static string PathOf(string page) =>
        Path.Combine(Folder, Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(page)))[..24] + ".mp4");
}
