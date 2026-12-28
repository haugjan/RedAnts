using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using RedAnts.Show.Agent.Cloud;

namespace RedAnts.Show.Agent.Animations;

public sealed partial class AnimationTemplates(AgentConfig config, PayloadStore payload, ILogger<AnimationTemplates> log) : BackgroundService
{
    static readonly string[] Types = [".html", ".js", ".css"];
    static readonly TimeSpan Idle = TimeSpan.FromMinutes(10);
    public const string DownloadPath = "/api/halle/animation/templates";

    readonly HttpClient _http = new() { Timeout = TimeSpan.FromMinutes(2) };
    readonly object _gate = new();
    readonly ConcurrentDictionary<string, string> _clipVersions = new();
    readonly ConcurrentDictionary<string, string> _clipEnds = new();
    string? _version;
    TaskCompletionSource _wake = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public static string Folder => Path.Combine(AgentConfig.DataDir, "animation");

    public static string BuiltIn => Path.Combine(AppContext.BaseDirectory, "wwwroot", "animation");

    public event Action? Changed;

    public bool Synced => Directory.Exists(Folder) && Directory.EnumerateFiles(Folder).Any(IsTemplateFile);

    public string? EffectiveFolder => Synced ? Folder : Directory.Exists(BuiltIn) ? BuiltIn : null;

    public string Version
    {
        get { lock (_gate) return _version ??= EffectiveFolder is { } folder ? VersionOf(folder) : AgentConfig.Version; }
    }

    public string VersionFor(string clip) =>
        _clipVersions.GetOrAdd(clip, wanted => EffectiveFolder is { } folder ? VersionOf(folder, wanted) : AgentConfig.Version + "/" + wanted);

    public bool Exists(string clip) => EffectiveFolder is { } folder && File.Exists(Path.Combine(folder, ClipFile(clip)));

    // Was am Ende geschieht, sagt die Vorlage selbst, mit <meta name="end">: «zurueck» geht nach
    // einer Weile auf das Spielbild, «stehen» lässt das letzte Bild stehen, bis die nächste Taste
    // kommt, «schlaufe» spielt von vorn. Ohne Angabe bleibt es beim bisherigen Verhalten.
    public string EndOf(string clip) => _clipEnds.GetOrAdd(clip, ReadEnd);

    string ReadEnd(string clip)
    {
        if (EffectiveFolder is not { } folder) return ClipEnd.Back;
        var file = Path.Combine(folder, ClipFile(clip));
        if (!File.Exists(file)) return ClipEnd.Back;
        try { return ClipEnd.Of(EndMeta().Match(File.ReadAllText(file)) is { Success: true } found ? found.Groups[1].Value : ""); }
        catch (IOException) { return ClipEnd.Back; }
    }

    [GeneratedRegex("<meta\\s+name=\"end\"\\s+content=\"([^\"]*)\"", RegexOptions.IgnoreCase)]
    private static partial Regex EndMeta();

    public static string ClipFile(string clip) => clip + ".html";

    public static bool IsTemplate(string name) =>
        Types.Contains(Path.GetExtension(name).ToLowerInvariant()) && name.IndexOfAny(['/', '\\']) < 0 && !name.Contains("..");

    static bool IsTemplateFile(string path) => IsTemplate(Path.GetFileName(path));

    static bool IsClipFile(string path) => Path.GetExtension(path).Equals(".html", StringComparison.OrdinalIgnoreCase);

    // The sync writes into the very folder this reads, so a file can vanish or be held open
    // between the listing and the read. That is a moment, not a fault: try again.
    public static string VersionOf(string folder, string? clip = null)
    {
        for (var attempt = 3; ; attempt--)
        {
            try { return Hashed(folder, clip); }
            catch (IOException) when (attempt > 1) { }
            catch (UnauthorizedAccessException) when (attempt > 1) { }
            Thread.Sleep(50);
        }
    }

    static string Hashed(string folder, string? clip)
    {
        var text = new StringBuilder();
        foreach (var file in Directory.GetFiles(folder, "*.*", SearchOption.TopDirectoryOnly)
                     .Where(IsTemplateFile)
                     .Where(file => clip is null || !IsClipFile(file) || Path.GetFileName(file) == ClipFile(clip))
                     .Order(StringComparer.Ordinal))
            text.Append(Path.GetFileName(file)).Append('\n').Append(File.ReadAllText(file).Replace("\r\n", "\n")).Append('\n');
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())))[..16];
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
                catch (Exception e) { log.LogWarning("Animationsvorlagen: {Message}", e.Message); }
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
        if (payload.Current.AnimationTemplates is not { Length: > 0 } wanted || wanted == Version) return;
        var url = $"{config.Cloud}{DownloadPath}?hall={Uri.EscapeDataString(config.HallId)}&key={Uri.EscapeDataString(config.Key)}";
        using var answer = await _http.GetAsync(url, stop);
        if (!answer.IsSuccessStatusCode) throw new HttpRequestException($"Antwort {(int)answer.StatusCode} beim Laden der Vorlagen");
        var bundle = await answer.Content.ReadFromJsonAsync<Bundle>(PayloadJson.Options, stop) ?? throw new InvalidDataException("leere Antwort beim Laden der Vorlagen");
        var files = bundle.Files.Where(file => IsTemplate(file.Name)).ToList();
        if (files.Count == 0) throw new InvalidDataException("keine Vorlagen in der Antwort");
        Install(files);
        var now = Version;
        if (now == bundle.Version) log.LogInformation("Animationsvorlagen vom Backoffice übernommen, Stand {Version}", now);
        else log.LogWarning("Animationsvorlagen übernommen, aber Stand {Local} statt {Cloud} wie im Backoffice", now, bundle.Version);
        Changed?.Invoke();
    }

    void Install(List<TemplateFile> files)
    {
        var fresh = Folder + ".neu";
        if (Directory.Exists(fresh)) Directory.Delete(fresh, true);
        Directory.CreateDirectory(fresh);
        foreach (var file in files)
            File.WriteAllText(Path.Combine(fresh, file.Name), file.Content.Replace("\r\n", "\n"), new UTF8Encoding(false));
        lock (_gate)
        {
            Directory.CreateDirectory(Folder);
            foreach (var old in Directory.GetFiles(Folder).Where(IsTemplateFile)) File.Delete(old);
            foreach (var file in Directory.GetFiles(fresh)) File.Move(file, Path.Combine(Folder, Path.GetFileName(file)), overwrite: true);
            Directory.Delete(fresh, true);
            _version = null;
            _clipVersions.Clear();
            _clipEnds.Clear();
        }
    }

    sealed record Bundle(string Version, IReadOnlyList<TemplateFile> Files);

    sealed record TemplateFile(string Name, string Content);
}
