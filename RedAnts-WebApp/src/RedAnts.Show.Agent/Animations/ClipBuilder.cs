using System.Collections.Concurrent;
using System.Diagnostics;
using RedAnts.Show.Agent.Cloud;

namespace RedAnts.Show.Agent.Animations;

public sealed class ClipBuilder(
    AgentConfig config,
    PayloadStore payload,
    RosterPictures pictures,
    ClipCatalog catalog,
    ClipLibrary library,
    ClipRenderer renderer,
    AnimationTemplates templates,
    ILogger<ClipBuilder> log) : BackgroundService
{
    readonly SemaphoreSlim _request = new(0);
    readonly object _gate = new();
    readonly ConcurrentQueue<ClipJob> _rush = new();
    readonly SemaphoreSlim _quickGate = new(1, 1);
    HeadlessBrowser? _quick;
    string _quickVersion = "";
    string _mode = config.ClipBuild;

    public event Action? Changed;

    public string Status { get; private set; } = "";

    public bool Running { get; private set; }

    public void Request(string mode)
    {
        lock (_gate) _mode = mode == AgentConfig.BuildAll ? AgentConfig.BuildAll : AgentConfig.BuildMissing;
        _request.Release();
    }

    public void Rush(ClipJob job)
    {
        if (library.Has(job) || _rush.Any(queued => queued.Key == job.Key)) return;
        _rush.Enqueue(job);
        _request.Release();
    }

    internal async Task<NdiFrame?> QuickStillAsync(ClipJob job, CancellationToken stop)
    {
        if (!OperatingSystem.IsWindows() || HeadlessBrowser.Find() is not { } browser) return null;
        await _quickGate.WaitAsync(stop);
        try
        {
            if (_quick is { } stale && _quickVersion != templates.Version)
            {
                await stale.DisposeAsync();
                _quick = null;
            }
            _quick ??= await HeadlessBrowser.StartAsync(browser, stop);
            _quickVersion = templates.Version;
            try
            {
                return await renderer.StillAsync(_quick, job, stop);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.LogWarning("Standbild für {Clip} misslang: {Message}", job.Label, e.Message);
                await _quick.DisposeAsync();
                _quick = null;
                return null;
            }
        }
        finally
        {
            _quickGate.Release();
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        if (_mode.Length > 0) _request.Release();
        try
        {
            while (!stop.IsCancellationRequested)
            {
                await _request.WaitAsync(stop);
                string mode;
                lock (_gate) { mode = _mode; _mode = ""; }
                if (mode.Length == 0 && _rush.IsEmpty) continue;
                try { await BuildAsync(mode, stop); }
                catch (OperationCanceledException) when (stop.IsCancellationRequested) { return; }
                catch (Exception e)
                {
                    log.LogWarning("Clips konnten nicht erzeugt werden: {Message}", e.Message);
                    Report($"Clips: Fehler – {e.Message}", false);
                }
            }
        }
        finally
        {
            if (_quick is { } quick) await quick.DisposeAsync();
        }
    }

    async Task BuildAsync(string mode, CancellationToken stop)
    {
        if (!OperatingSystem.IsWindows())
        {
            Report("Clips: nur unter Windows", false);
            return;
        }
        if (HeadlessBrowser.Find() is not { } browser)
        {
            Report("Clips: kein Chrome oder Edge gefunden", false);
            return;
        }
        var batch = new List<ClipJob>();
        if (mode.Length > 0)
        {
            Report("Clips: warte auf Spiel und Kader …", true);
            while (payload.Game.Home.Players.Count + payload.Game.Away.Players.Count == 0) await Task.Delay(2000, stop);
            if (payload.Current.Roster is { } roster) await pictures.SyncAsync(roster, stop);
            if (mode == AgentConfig.BuildAll) library.Clear();
            batch = Ordered(catalog.All().Where(job => !library.Has(job)));
        }
        if (batch.Count == 0 && _rush.IsEmpty)
        {
            Report("Clips: alle vorhanden", false);
            return;
        }
        var queue = new ConcurrentQueue<ClipJob>(batch);
        var progress = new ClipProgress(batch.Count(job => Urgent(job)), batch.Count);
        var watch = Stopwatch.StartNew();
        var workers = Math.Clamp(Math.Min(Environment.ProcessorCount / 2, batch.Count + _rush.Count), 1, 8);
        Report(progress.Text(TimeSpan.Zero), true);
        log.LogInformation("Erzeuge {Count} Clips mit {Workers} Browsern", batch.Count, workers);
        await Task.WhenAll(Enumerable.Range(0, workers).Select(async _ =>
        {
            await using var session = await HeadlessBrowser.StartAsync(browser, stop);
            while (TryTake(queue, out var job, out var rushed))
            {
                var ok = true;
                if (!library.Has(job))
                {
                    try { await renderer.RenderAsync(session, job, stop); }
                    catch (Exception e) when (e is not OperationCanceledException)
                    {
                        ok = false;
                        log.LogWarning("Clip {Clip} misslang: {Message}", job.Label, e.Message);
                    }
                }
                if (rushed) continue;
                progress.Finished(Urgent(job), ok);
                Report(progress.Text(watch.Elapsed), true);
            }
        }));
        var summary = progress.Summary(watch.Elapsed);
        log.LogInformation("{Summary}", summary);
        Report(summary, false);
    }

    bool TryTake(ConcurrentQueue<ClipJob> queue, out ClipJob job, out bool rushed)
    {
        rushed = _rush.TryDequeue(out job!);
        return rushed || queue.TryDequeue(out job!);
    }

    public static List<ClipJob> Ordered(IEnumerable<ClipJob> jobs) =>
        jobs.OrderBy(job => ClipKinds.Priority(job.Clip, job.Penalty)).ToList();

    public static bool Urgent(ClipJob job) => ClipKinds.Priority(job.Clip, job.Penalty) == 0;

    void Report(string status, bool running)
    {
        Status = status;
        Running = running;
        Changed?.Invoke();
    }
}
