using System.Security.Cryptography;
using System.Text;
using RedAnts.Show.Agent.Cloud;

namespace RedAnts.Show.Agent.Animations;

public sealed class RosterPictures(AgentConfig config, PayloadStore payload, ILogger<RosterPictures> log) : BackgroundService
{
    static readonly TimeSpan Idle = TimeSpan.FromMinutes(10);
    static readonly TimeSpan RetryAfter = TimeSpan.FromMinutes(5);
    const string FallbackExtension = ".png";

    readonly HttpClient _http = new() { Timeout = TimeSpan.FromMinutes(1) };
    readonly SemaphoreSlim _one = new(1, 1);
    readonly Dictionary<string, DateTimeOffset> _failed = new(StringComparer.Ordinal);

    TaskCompletionSource _wake = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public static string Folder => Path.Combine(AgentConfig.DataDir, "roster");

    public string? LocalPath(string? url)
    {
        var file = PathOf(url);
        return file is not null && File.Exists(file) ? file : null;
    }

    public async Task SyncAsync(RosterPayload roster, CancellationToken stop)
    {
        var missing = Urls(roster).Where(url => LocalPath(url) is null && !RecentlyFailed(url)).ToList();
        if (missing.Count == 0) return;
        await _one.WaitAsync(stop);
        try
        {
            log.LogInformation("Kaderbilder: {Missing} Bilder werden geladen", missing.Count);
            var loaded = 0;
            foreach (var url in missing)
            {
                if (stop.IsCancellationRequested) return;
                if (LocalPath(url) is not null || await DownloadAsync(url, stop)) loaded++;
            }
            log.LogInformation("Kaderbilder: {Loaded} von {Missing} Bildern liegen lokal", loaded, missing.Count);
        }
        finally { _one.Release(); }
    }

    public static IEnumerable<string> Urls(RosterPayload roster) =>
        (roster.Clubs ?? [])
            .SelectMany(club => (club.Players ?? []).SelectMany(player => (player.Sponsors ?? []).Prepend(player.Portrait)).Prepend(club.Logo))
            .OfType<string>()
            .Select(url => url.Trim())
            .Where(url => url.Length > 0)
            .Distinct(StringComparer.Ordinal);

    public static string? FileName(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        var clean = url.Trim();
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(clean)))[..24];
        return hash + ExtensionOf(clean);
    }

    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        payload.Changed += Wake;
        try
        {
            while (!stop.IsCancellationRequested)
            {
                try
                {
                    if (payload.Current.Roster is { } roster) await SyncAsync(roster, stop);
                }
                catch (OperationCanceledException) { break; }
                catch (Exception e) { log.LogDebug("Kaderbilder: {Message}", e.Message); }
                try { await _wake.Task.WaitAsync(Idle, stop); }
                catch (TimeoutException) { }
                catch (OperationCanceledException) { break; }
                _wake = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            }
        }
        finally { payload.Changed -= Wake; }
    }

    void Wake() => _wake.TrySetResult();

    bool RecentlyFailed(string url)
    {
        lock (_failed) return _failed.TryGetValue(url, out var when) && DateTimeOffset.UtcNow - when < RetryAfter;
    }

    void Failed(string url, string reason)
    {
        lock (_failed) _failed[url] = DateTimeOffset.UtcNow;
        log.LogWarning("Kaderbilder: {Url} gescheitert: {Reason}", url, reason);
    }

    async Task<bool> DownloadAsync(string url, CancellationToken stop)
    {
        var file = PathOf(url);
        var source = Resolve(url);
        if (file is null || source is null)
        {
            Failed(url, "keine gültige Adresse");
            return false;
        }
        try
        {
            using var answer = await _http.GetAsync(source, stop);
            if (!answer.IsSuccessStatusCode)
            {
                Failed(url, $"Antwort {(int)answer.StatusCode}");
                return false;
            }
            var kind = answer.Content.Headers.ContentType?.MediaType ?? "";
            if (!kind.StartsWith("image/", StringComparison.OrdinalIgnoreCase)
                && !kind.Equals("application/octet-stream", StringComparison.OrdinalIgnoreCase))
            {
                Failed(url, $"Antwort ist {kind}, kein Bild");
                return false;
            }
            Directory.CreateDirectory(Folder);
            var temp = file + ".teil";
            await using (var target = File.Create(temp))
                await answer.Content.CopyToAsync(target, stop);
            File.Move(temp, file, overwrite: true);
            return true;
        }
        catch (Exception e) when ((e is HttpRequestException or IOException or UnauthorizedAccessException or TaskCanceledException) && !stop.IsCancellationRequested)
        {
            Failed(url, e.Message);
            return false;
        }
    }

    Uri? Resolve(string url) => Source(config.Cloud, url);

    public static Uri? Source(string cloud, string url)
    {
        var clean = url.Trim();
        if (clean.StartsWith("//", StringComparison.Ordinal)) return null;
        if (!clean.StartsWith('/') && Uri.TryCreate(clean, UriKind.Absolute, out var absolute))
            return absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps ? absolute : null;
        return Uri.TryCreate(cloud.TrimEnd('/') + "/", UriKind.Absolute, out var root) && Uri.TryCreate(root, clean, out var resolved) ? resolved : null;
    }

    static string? PathOf(string? url) => FileName(url) is { } name ? Path.Combine(Folder, name) : null;

    static string ExtensionOf(string url)
    {
        var path = url.Split('?', '#')[0];
        var extension = Path.GetExtension(path).ToLowerInvariant();
        return extension.Length is > 1 and <= 6 && extension.Skip(1).All(char.IsAsciiLetterOrDigit) ? extension : FallbackExtension;
    }
}
