using RedAnts.Show.Agent.Cloud;
using RedAnts.Show.Agent.Keys;

namespace RedAnts.Show.Agent.Animations;

public sealed class LedAnimator(
    AgentConfig config,
    PayloadStore payload,
    ClipCatalog catalog,
    ClipLibrary library,
    ILogger<LedAnimator> log) : IAsyncDisposable
{
    public const string LiveScreen = "live";

    readonly object _gate = new();
    readonly Dictionary<string, string> _penalties = new(StringComparer.OrdinalIgnoreCase);
    NdiOutput? _output;
    bool _opened;
    CancellationTokenSource? _running;

    public bool Enabled => payload.Hall.PlayerAnimations;

    public string Source => config.NdiName;

    public bool Sending => _output is not null;

    public void Open()
    {
        if (!Enabled || _opened) return;
        _opened = true;
        _output = NdiOutput.TryOpen(config.NdiMachine, config.NdiSource, log);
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
        if (!Enabled || _output is not { } output || ctx.Player is not { } player) return false;
        var penalty = ctx.Penalty;
        if (penalty.Length == 0) lock (_gate) penalty = _penalties.GetValueOrDefault($"{ctx.Side}:{player.Number}", "");
        if (catalog.For(ctx.Side, player, ctx.Event, penalty) is not { } job) return false;
        var clip = library.PathOf(job);
        if (!library.Has(job))
        {
            log.LogWarning("Clip fehlt für {Clip}, die Spielerin kommt auf dem alten Weg", job.Label);
            return false;
        }
        if (payload.Hall.LedCommand(LiveScreen) is not { Length: > 0 })
        {
            log.LogWarning("Keine LED-Vorlage {Screen} für die NDI-Animation", LiveScreen);
            return false;
        }

        CancelReturn();
        var running = CancellationTokenSource.CreateLinkedTokenSource(stop);
        await output.PrepareAsync(clip, running.Token);
        await showScreen(LiveScreen);
        lock (_gate) _running = running;
        _ = Task.Run(() => PlayThenReturnAsync(output, clip, backToGame, running));
        return true;
    }

    async Task PlayThenReturnAsync(NdiOutput output, string clip, Func<Task> backToGame, CancellationTokenSource running)
    {
        try
        {
            await output.PlayAsync(clip, running.Token);
            await Task.Delay(TimeSpan.FromSeconds(Math.Max(0, config.AnimationHold)), running.Token);
            lock (_gate) if (_running == running) _running = null;
            await backToGame();
        }
        catch (OperationCanceledException) { }
        catch (Exception e) { log.LogWarning("Animation brach ab: {Message}", e.Message); }
        finally { running.Dispose(); }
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

    public void Black() => _output?.Clear();

    public async ValueTask DisposeAsync()
    {
        CancelReturn();
        if (_output is { } output) await output.DisposeAsync();
    }
}
