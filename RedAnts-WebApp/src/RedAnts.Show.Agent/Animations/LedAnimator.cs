using System.Diagnostics;
using RedAnts.Show.Agent.Cloud;
using RedAnts.Show.Agent.Keys;

namespace RedAnts.Show.Agent.Animations;

public sealed class LedAnimator(
    AgentConfig config,
    PayloadStore payload,
    ClipCatalog catalog,
    ClipLibrary library,
    ClipBuilder builder,
    LedMediaFiles media,
    MediaClips pages,
    ILogger<LedAnimator> log) : IAsyncDisposable
{
    public const string LiveScreen = "live";
    public const int HoldSeconds = 9;

    readonly object _gate = new();
    readonly Dictionary<string, string> _penalties = new(StringComparer.OrdinalIgnoreCase);
    NdiOutput? _output;
    bool _opened;
    CancellationTokenSource? _running;

    public bool Enabled => payload.Hall.PlayerAnimations;

    public string Source => config.NdiName;

    public bool Sending => _output is not null;

    public NdiPicture? OnWall { get; private set; }

    public void Open()
    {
        if (!Enabled || _opened) return;
        _opened = true;
        var devices = payload.Hall.Devices;
        _output = NdiOutput.TryOpen(config.NdiMachine, config.NdiSource, devices.LedWidth, devices.LedSignalHeight, log);
        if (_output is null) log.LogWarning("NDI ist nicht verfügbar, die Spielerinnen kommen auf dem alten Weg an die LED-Wand");
        else log.LogInformation("LED-Animationen senden als NDI-Quelle {Source}", _output.SourceName);
    }

    public void NotePenalty(KeyContext ctx)
    {
        if (ctx.Player is null || ctx.Penalty.Length == 0) return;
        lock (_gate) _penalties[$"{ctx.Side}:{ctx.Player.Number}"] = ctx.Penalty;
    }

    public void CancelReturn()
    {
        CancellationTokenSource? running;
        lock (_gate) { running = _running; _running = null; }
        try { running?.Cancel(); }
        catch (ObjectDisposedException) { }
    }

    public async Task<bool> TryShowAsync(KeyContext ctx, Func<string, Task> showScreen, Func<Task> backToGame, CancellationToken stop)
    {
        if (!Enabled || _output is not { } output) return false;
        ClipJob? job;
        if (ctx.Player is { } player)
        {
            var penalty = ctx.Penalty;
            if (penalty.Length == 0) lock (_gate) penalty = _penalties.GetValueOrDefault($"{ctx.Side}:{player.Number}", "");
            job = catalog.For(ctx.Side, player, ctx.Event, penalty);
        }
        else job = catalog.ForTeam(ctx.Side, ctx.Event);
        if (job is null) return false;
        if (payload.Hall.LedCommand(LiveScreen) is not { Length: > 0 })
        {
            log.LogWarning("Keine LED-Vorlage {Screen} für die NDI-Animation", LiveScreen);
            return false;
        }
        return library.Has(job)
            ? await PlayClipAsync(output, job, showScreen, backToGame, stop)
            : await ShowStillAsync(output, job, showScreen, backToGame, stop);
    }

    async Task<bool> PlayClipAsync(NdiOutput output, ClipJob job, Func<string, Task> showScreen, Func<Task> backToGame, CancellationToken stop)
    {
        var clip = library.PathOf(job);
        CancelReturn();
        var running = CancellationTokenSource.CreateLinkedTokenSource(stop);
        await output.PrepareAsync(clip, running.Token);
        OnWall = new NdiPicture(clip, true, DateTimeOffset.UtcNow.Ticks);
        await showScreen(LiveScreen);
        lock (_gate) _running = running;
        _ = Task.Run(() => PlayThenReturnAsync(output, clip, backToGame, running));
        return true;
    }

    async Task<bool> ShowStillAsync(NdiOutput output, ClipJob job, Func<string, Task> showScreen, Func<Task> backToGame, CancellationToken stop)
    {
        var still = await builder.QuickStillAsync(job, stop);
        if (still is null)
        {
            log.LogWarning("Clip fehlt für {Clip}, die Spielerin kommt auf dem alten Weg", job.Label);
            return false;
        }
        log.LogInformation("Clip fehlt für {Clip}, die Wand zeigt das Endbild und der Clip wird nachgeholt", job.Label);
        CancelReturn();
        var running = CancellationTokenSource.CreateLinkedTokenSource(stop);
        output.ShowStill(still);
        OnWall = new NdiPicture(library.StillPathOf(job), false, DateTimeOffset.UtcNow.Ticks);
        await showScreen(LiveScreen);
        lock (_gate) _running = running;
        _ = Task.Run(() => HoldThenReturnAsync(Hold(TimeSpan.Zero), backToGame, running));
        builder.Rush(job);
        return true;
    }

    public TimeSpan Hold(TimeSpan played) =>
        TimeSpan.FromSeconds(Math.Max(0, HoldSeconds - played.TotalSeconds) + Math.Max(0, config.AnimationHold));

    async Task PlayThenReturnAsync(NdiOutput output, string clip, Func<Task> backToGame, CancellationTokenSource running)
    {
        var watch = Stopwatch.StartNew();
        try { await output.PlayAsync(clip, running.Token); }
        catch (OperationCanceledException) { running.Dispose(); return; }
        catch (Exception e)
        {
            log.LogWarning("Animation brach ab: {Message}", e.Message);
            running.Dispose();
            return;
        }
        await HoldThenReturnAsync(Hold(watch.Elapsed), backToGame, running);
    }

    async Task HoldThenReturnAsync(TimeSpan hold, Func<Task> backToGame, CancellationTokenSource running)
    {
        try
        {
            await Task.Delay(hold, running.Token);
            lock (_gate) if (_running == running) _running = null;
            await backToGame();
        }
        catch (OperationCanceledException) { }
        catch (Exception e) { log.LogWarning("Animation brach ab: {Message}", e.Message); }
        finally { running.Dispose(); }
    }

    // An LED medium from the cloud: a picture stays until the next LED action, a clip plays
    // once and keeps its last frame. Neither returns to the game screen on its own.
    public async Task ShowMediumAsync(LedMediumPayload medium, Func<string, Task> showScreen, CancellationToken stop)
    {
        if (!Enabled || _output is not { } output)
            throw new InvalidOperationException("die NDI-Ausgabe des Agenten läuft nicht");
        if (payload.Hall.LedCommand(LiveScreen) is not { Length: > 0 })
            throw new InvalidOperationException($"es fehlt die LED-Vorlage «{LiveScreen}» für die NDI-Ausgabe");
        var file = medium.IsHtml ? await pages.ClipAsync(medium, stop) : await media.LocalAsync(medium, stop);
        CancelReturn();
        if (medium.IsClip || medium.IsHtml)
        {
            await output.PrepareAsync(file, stop);
            OnWall = new NdiPicture(file, true, DateTimeOffset.UtcNow.Ticks);
            await showScreen(LiveScreen);
            _ = Task.Run(async () =>
            {
                try { await output.PlayAsync(file, CancellationToken.None); }
                catch (Exception e) { log.LogWarning("Clip {Name} brach ab: {Message}", medium.Name, e.Message); }
            });
            return;
        }
        var devices = payload.Hall.Devices;
        output.ShowStill(await Task.Run(() => Stills.Of(file, devices.LedWidth, devices.LedHeight), stop));
        OnWall = new NdiPicture(file, false, DateTimeOffset.UtcNow.Ticks);
        await showScreen(LiveScreen);
    }

    public async Task<bool> PreviewAsync(ClipJob job, CancellationToken stop)
    {
        if (_output is not { } output || !library.Has(job)) return false;
        CancelReturn();
        var clip = library.PathOf(job);
        await output.PrepareAsync(clip, stop);
        _ = Task.Run(async () =>
        {
            try { await output.PlayAsync(clip, CancellationToken.None); }
            catch (Exception e) { log.LogWarning("Vorschau brach ab: {Message}", e.Message); }
        });
        return true;
    }

    public void Black()
    {
        OnWall = null;
        _output?.Clear();
    }

    public async ValueTask DisposeAsync()
    {
        CancelReturn();
        if (_output is { } output) await output.DisposeAsync();
    }
}

public sealed record NdiPicture(string File, bool Clip, long Since);
