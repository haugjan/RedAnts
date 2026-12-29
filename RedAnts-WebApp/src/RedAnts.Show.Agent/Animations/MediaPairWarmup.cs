using RedAnts.Show.Agent.Cloud;

namespace RedAnts.Show.Agent.Animations;

// Screen und Bande zu einem Hallenbild zusammenzulegen dauert so lange, wie der Film lang ist.
// Beim ersten Tastendruck wäre das eine Minute Warten, und niemand drückt in der Pause und
// wartet dann. Also wird jedes Paar im Voraus zusammengelegt, sobald die Konfiguration da ist,
// und liegt fertig in «data\paare», bis sich eines der beiden Medien ändert.
public sealed class MediaPairWarmup(
    PayloadStore payload,
    MediaPairs pairs,
    ILogger<MediaPairWarmup> log) : BackgroundService
{
    static readonly TimeSpan Idle = TimeSpan.FromMinutes(10);

    TaskCompletionSource _wake = new(TaskCreationOptions.RunContinuationsAsynchronously);

    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        payload.Changed += Wake;
        try
        {
            while (!stop.IsCancellationRequested)
            {
                try { await ReadyAsync(stop); }
                catch (OperationCanceledException) { break; }
                catch (Exception e) { log.LogDebug("Hallenbilder: {Message}", e.Message); }
                try { await _wake.Task.WaitAsync(Idle, stop); }
                catch (TimeoutException) { }
                catch (OperationCanceledException) { break; }
                _wake = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            }
        }
        finally { payload.Changed -= Wake; }
    }

    void Wake() => _wake.TrySetResult();

    async Task ReadyAsync(CancellationToken stop)
    {
        var wanted = payload.Media.Where(m => !m.IsHtml).ToList();
        if (wanted.Count == 0) return;
        foreach (var wall in wanted)
        {
            if (payload.BandFor(wall.Id) is not { } band) continue;
            try { await pairs.OfAsync(wall, band, stop); }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                log.LogWarning("{Wall} und {Band} liessen sich nicht zusammenlegen: {Message}", wall.Name, band.Name, e.Message);
            }
        }
        Prune(wanted.Select(m => m.Id).ToList());
    }

    // Ein Medium, das es nicht mehr gibt, lässt sein Bild liegen. Was zu einem bekannten Medium
    // gehört, bleibt: auch ein Bild ohne Bande, das eine Taste eben erst zusammengelegt hat.
    static void Prune(IReadOnlyCollection<string> known)
    {
        if (known.Count == 0 || !Directory.Exists(MediaPairs.Folder)) return;
        foreach (var file in Directory.GetFiles(MediaPairs.Folder))
        {
            if (file.EndsWith(".part.mp4", StringComparison.OrdinalIgnoreCase)) continue;
            var name = Path.GetFileName(file);
            if (known.Any(id => MediaPairs.Belongs(name, id) || MediaPairs.Carries(name, id))) continue;
            try { File.Delete(file); }
            catch (IOException) { }
        }
    }
}
