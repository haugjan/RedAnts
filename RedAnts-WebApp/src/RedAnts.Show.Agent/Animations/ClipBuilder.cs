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
    ILogger<ClipBuilder> log) : BackgroundService
{
    readonly SemaphoreSlim _request = new(0);
    readonly object _gate = new();
    string _mode = config.ClipBuild;

    public event Action? Changed;

    public string Status { get; private set; } = "";

    public bool Running { get; private set; }

    public void Request(string mode)
    {
        lock (_gate) _mode = mode == AgentConfig.BuildAll ? AgentConfig.BuildAll : AgentConfig.BuildMissing;
        _request.Release();
    }

    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        if (_mode.Length > 0) _request.Release();
        while (!stop.IsCancellationRequested)
        {
            await _request.WaitAsync(stop);
            string mode;
            lock (_gate) { mode = _mode; _mode = ""; }
            if (mode.Length == 0) continue;
            try { await BuildAsync(mode, stop); }
            catch (OperationCanceledException) when (stop.IsCancellationRequested) { return; }
            catch (Exception e)
            {
                log.LogWarning("Clips konnten nicht erzeugt werden: {Message}", e.Message);
                Report($"Clips: Fehler – {e.Message}", false);
            }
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
        Report("Clips: warte auf Spiel und Kader …", true);
        while (payload.Game.Home.Players.Count + payload.Game.Away.Players.Count == 0) await Task.Delay(2000, stop);
        if (payload.Current.Roster is { } roster) await pictures.SyncAsync(roster, stop);
        if (mode == AgentConfig.BuildAll) library.Clear();

        var jobs = catalog.All().Where(job => !library.Has(job)).OrderBy(job => ClipKinds.Priority(job.Clip, job.Penalty)).ToList();
        if (jobs.Count == 0)
        {
            Report("Clips: alle vorhanden", false);
            return;
        }
        var queue = new ConcurrentQueue<ClipJob>(jobs);
        var done = 0;
        var failed = 0;
        var watch = Stopwatch.StartNew();
        var workers = Math.Clamp(Environment.ProcessorCount / 2, 1, 8);
        Report($"Clips: 0 / {jobs.Count}", true);
        log.LogInformation("Erzeuge {Count} Clips mit {Workers} Browsern", jobs.Count, workers);
        await Task.WhenAll(Enumerable.Range(0, workers).Select(async _ =>
        {
            await using var session = await HeadlessBrowser.StartAsync(browser, stop);
            while (queue.TryDequeue(out var job))
            {
                if (library.Has(job)) continue;
                try { await renderer.RenderAsync(session, job, stop); }
                catch (Exception e) when (e is not OperationCanceledException)
                {
                    Interlocked.Increment(ref failed);
                    log.LogWarning("Clip {Clip} misslang: {Message}", job.Label, e.Message);
                }
                var count = Interlocked.Increment(ref done);
                var left = watch.Elapsed / count * (jobs.Count - count);
                Report($"Clips: {count} / {jobs.Count}, noch ca. {Math.Ceiling(left.TotalMinutes)} min", true);
            }
        }));
        var summary = failed > 0 ? $"Clips: {jobs.Count - failed} erzeugt, {failed} fehlgeschlagen" : $"Clips: {jobs.Count} erzeugt in {Math.Ceiling(watch.Elapsed.TotalMinutes)} min";
        log.LogInformation("{Summary}", summary);
        Report(summary, false);
    }

    void Report(string status, bool running)
    {
        Status = status;
        Running = running;
        Changed?.Invoke();
    }
}
