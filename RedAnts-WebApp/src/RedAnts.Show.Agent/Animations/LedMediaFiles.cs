using RedAnts.Show.Agent.Cloud;

namespace RedAnts.Show.Agent.Animations;

// Keeps a local copy of every LED medium, so a button shows it without waiting for the download.
public sealed class LedMediaFiles(AgentConfig config, PayloadStore payload, ILogger<LedMediaFiles> log) : BackgroundService
{
    static readonly TimeSpan Idle = TimeSpan.FromMinutes(10);
    static readonly TimeSpan RetryAfter = TimeSpan.FromMinutes(2);

    readonly HttpClient _http = new() { Timeout = TimeSpan.FromMinutes(10) };
    readonly SemaphoreSlim _one = new(1, 1);
    readonly Dictionary<string, DateTimeOffset> _failed = new(StringComparer.Ordinal);

    TaskCompletionSource _wake = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public static string Folder => Path.Combine(AgentConfig.DataDir, "media");

    public static string PathOf(LedMediumPayload medium) => Path.Combine(Folder, RosterPictures.FileName(medium.Url)!);

    // The local file, downloaded now when the background copy has not got to it yet.
    public async Task<string> LocalAsync(LedMediumPayload medium, CancellationToken stop)
    {
        var file = PathOf(medium);
        if (File.Exists(file)) return file;
        await _one.WaitAsync(stop);
        try
        {
            if (!File.Exists(file)) await DownloadAsync(medium, stop);
        }
        finally { _one.Release(); }
        return file;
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
                catch (Exception e) { log.LogDebug("LED-Medien: {Message}", e.Message); }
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
        var missing = payload.Media.Where(m => !File.Exists(PathOf(m)) && !RecentlyFailed(m.Url)).ToList();
        if (missing.Count == 0) return;
        log.LogInformation("LED-Medien: {Missing} Dateien werden geladen", missing.Count);
        foreach (var medium in missing)
        {
            await _one.WaitAsync(stop);
            try
            {
                if (!File.Exists(PathOf(medium))) await DownloadAsync(medium, stop);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                lock (_failed) _failed[medium.Url] = DateTimeOffset.UtcNow;
                log.LogWarning("LED-Medium {Name} liess sich nicht laden: {Message}", medium.Name, e.Message);
            }
            finally { _one.Release(); }
        }
    }

    bool RecentlyFailed(string url)
    {
        lock (_failed) return _failed.TryGetValue(url, out var when) && DateTimeOffset.UtcNow - when < RetryAfter;
    }

    async Task DownloadAsync(LedMediumPayload medium, CancellationToken stop)
    {
        var source = RosterPictures.Source(config.Cloud, medium.Url)
            ?? throw new InvalidOperationException($"keine gültige Adresse: {medium.Url}");
        using var answer = await _http.GetAsync(source, HttpCompletionOption.ResponseHeadersRead, stop);
        if (!answer.IsSuccessStatusCode) throw new HttpRequestException($"Antwort {(int)answer.StatusCode}");
        var kind = answer.Content.Headers.ContentType?.MediaType ?? "";
        if (!medium.IsHtml && kind.StartsWith("text/", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"Antwort ist {kind}, kein Bild und kein Clip");
        Directory.CreateDirectory(Folder);
        var file = PathOf(medium);
        var temp = file + ".teil";
        await using (var target = File.Create(temp))
            await answer.Content.CopyToAsync(target, stop);
        File.Move(temp, file, overwrite: true);
        log.LogInformation("LED-Medium {Name} liegt lokal", medium.Name);
    }
}
