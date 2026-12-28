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
    MediaClips pages,
    LedBand band,
    MediaPairs pairs,
    AnimationTemplates templates,
    ILogger<LedAnimator> log) : IAsyncDisposable
{
    public const string LiveScreen = "live";
    public const int HoldSeconds = 9;

    readonly object _gate = new();
    readonly Dictionary<string, string> _penalties = new(StringComparer.OrdinalIgnoreCase);
    NdiOutput? _output;
    CancellationTokenSource? _step;
    bool _opened;
    bool _handedOver;
    CancellationTokenSource? _running;

    public bool Enabled => payload.Hall.PlayerAnimations || config.Rehearsal;

    // Eine Halle zeigt das Bild des Agenten, sobald sie irgendeine seiner Playlists kennt. Nur
    // «live» zu verlangen hiesse, eine Halle auszusperren, die bloss die vier neuen Namen fuehrt.
    bool CanSwitch => config.Rehearsal || Switch is { Length: > 0 };

    string Switch => ScreenPlaylists.All.FirstOrDefault(name => payload.Hall.LedCommand(name) is { Length: > 0 }) ?? "";

    // Welche Playlist die Halle oeffnet, sagt der Clip: ob die Bande darin steckt und ob das
    // Scoreboard eingeblendet bleibt. Fehlt die Vorlage in dieser Halle, nimmt sie die erste,
    // die sie kennt.
    string ScreenFor(ClipJob job)
    {
        var (band, scoreboard) = library.ShapeOf(job);
        return Offered(ScreenPlaylists.Name(band, scoreboard));
    }

    // Was auf die Wand geht: der Clip selbst, oder, wenn die Animation nur den Screen
    // beschreibt und im Backoffice eine Bande dazu steht, beide in einem Bild. Die Ausgabe hat
    // immer die Masse der ganzen Halle; ein Bild ohne Bande zoege sie sonst auseinander.
    async Task<(string File, bool Band)> WallAsync(ClipJob job, CancellationToken stop)
    {
        var file = library.PathOf(job);
        if (library.ShapeOf(job).Band) return (file, true);
        if (payload.BandFor(job.Clip) is not { } companion) return (file, false);
        return (await pairs.OverAsync(file, companion, stop), true);
    }

    string ScreenOf(ClipJob job, bool band) =>
        Offered(ScreenPlaylists.Name(band, library.ShapeOf(job).Scoreboard));

    string Offered(string wanted) =>
        payload.Hall.LedCommand(wanted) is { Length: > 0 } ? wanted : Switch is { Length: > 0 } other ? other : LiveScreen;

    public string Source => $"{NdiNames.Machine(payload.Hall.Devices, config)} ({NdiNames.Wall(payload.Hall.Devices, config)})";

    public bool Sending => _output is not null;

    public NdiPicture? OnWall { get; private set; }

    public void Open()
    {
        if (_handedOver || !Enabled || _opened) return;
        _opened = true;
        var devices = payload.Hall.Devices;
        var (breit, hoch) = ScreenPlaylists.Canvas(devices);
        _output = NdiOutput.TryOpen(NdiNames.Machine(devices, config), NdiNames.Wall(devices, config), breit, hoch, log);
        if (_output is null) log.LogWarning("NDI ist nicht verfügbar, die Spielerinnen kommen auf dem alten Weg an die LED-Wand");
        else log.LogInformation("LED-Animationen senden als NDI-Quelle {Source}", _output.SourceName);
    }

    // Only one sender may carry the NDI name, so measuring the hall first takes it over here.
    // Until it is handed back, a fresh payload must not quietly open a second sender.
    public async Task ReleaseAsync()
    {
        _handedOver = true;
        CancelReturn();
        OnWall = null;
        _opened = false;
        if (_output is { } old) { _output = null; await old.DisposeAsync(); }
    }

    public void TakeBack()
    {
        _handedOver = false;
        Open();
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
        if (!CanSwitch)
        {
            log.LogWarning("Keine LED-Vorlage für die NDI-Animation; erwartet wird eine von {Screens}", string.Join(", ", ScreenPlaylists.All));
            return false;
        }
        await ClearBandAsync();
        return library.Has(job)
            ? await PlayClipAsync(output, job, showScreen, backToGame, stop)
            : await ShowStillAsync(output, job, showScreen, backToGame, stop);
    }

    async Task<bool> PlayClipAsync(NdiOutput output, ClipJob job, Func<string, Task> showScreen, Func<Task> backToGame, CancellationToken stop)
    {
        var (clip, band) = await WallAsync(job, stop);
        CancelReturn();
        var running = CancellationTokenSource.CreateLinkedTokenSource(stop);
        await output.PrepareAsync(clip, band, running.Token);
        OnWall = new NdiPicture(clip, true, DateTimeOffset.UtcNow.Ticks);
        var fault = await SwitchedAsync(showScreen, ScreenOf(job, band));
        lock (_gate) _running = running;
        _ = Task.Run(() => PlayThenReturnAsync(output, clip, band, templates.EndOf(job.Clip), backToGame, running));
        if (fault is not null) throw new LedSwitchException(fault);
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
        var fault = await SwitchedAsync(showScreen, ScreenFor(job));
        lock (_gate) _running = running;
        if (templates.EndOf(job.Clip) == ClipEnd.Back)
            _ = Task.Run(() => HoldThenReturnAsync(Hold(TimeSpan.Zero), backToGame, running));
        builder.Rush(job);
        if (fault is not null) throw new LedSwitchException(fault);
        return true;
    }

    public TimeSpan Hold(TimeSpan played) =>
        TimeSpan.FromSeconds(Math.Max(0, HoldSeconds - played.TotalSeconds) + Math.Max(0, config.AnimationHold));

    async Task PlayThenReturnAsync(NdiOutput output, string clip, bool whole, string ende, Func<Task> backToGame, CancellationTokenSource running)
    {
        var watch = Stopwatch.StartNew();
        try
        {
            await output.PlayAsync(clip, whole, running.Token);
            while (ende == ClipEnd.Loop && !running.IsCancellationRequested)
            {
                await output.PrepareAsync(clip, whole, running.Token);
                await output.PlayAsync(clip, whole, running.Token);
            }
        }
        catch (OperationCanceledException) { running.Dispose(); return; }
        catch (Exception e)
        {
            log.LogWarning("Animation brach ab: {Message}", e.Message);
            running.Dispose();
            return;
        }
        if (ende != ClipEnd.Back) { Done(running); return; }
        await HoldThenReturnAsync(Hold(watch.Elapsed), backToGame, running);
    }

    // Eine Animation, die stehenbleibt, gibt ihren Platz frei, ohne die Wand heimzuschicken:
    // das letzte Bild gehört jetzt der nächsten Taste und nicht mehr der Uhr.
    void Done(CancellationTokenSource running)
    {
        lock (_gate) if (_running == running) _running = null;
        running.Dispose();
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
        var output = Ready();
        CancelReturn();
        if (medium.IsHtml)
        {
            await PlayAndHoldAsync(output, await pages.ClipAsync(medium, stop), medium.Name, showScreen, stop, MediumScreen(null));
            return;
        }
        // Screen und Bande sind zwei Dateien, die Halle bekommt ein Bild: hier werden sie
        // zusammengelegt. Welche Bande zu diesem Medium gehoert, steht im Backoffice.
        var band = payload.BandFor(medium.Id);
        var pair = await pairs.OfAsync(medium, band, stop);
        var screen = MediumScreen(band);
        if (pair.Clip is { } clip)
        {
            await PlayAndHoldAsync(output, clip, medium.Name, showScreen, stop, screen);
            return;
        }
        output.ShowStill(pair.Still!);
        OnWall = new NdiPicture(pair.Picture ?? LedMediaFiles.PathOf(medium), false, DateTimeOffset.UtcNow.Ticks);
        Content = Task.CompletedTask;
        if (await SwitchedAsync(showScreen, screen) is { } refused) throw new LedSwitchException(refused);
    }

    // Ein Medium sagt nichts ueber das Scoreboard, also bleibt es stehen; die Bande laeuft mit,
    // sobald eine zum Medium gehoert.
    string MediumScreen(LedMediumPayload? band) => Offered(ScreenPlaylists.Name(band is not null, scoreboard: true));

    // A clip without a player, shown from a step the way a medium is: it plays once, keeps its
    // last frame and waits for the next LED action instead of returning to the game screen.
    public async Task ShowAnimationAsync(ClipJob job, Func<string, Task> showScreen, CancellationToken stop)
    {
        var output = Ready();
        CancelReturn();
        await ClearBandAsync();
        if (!library.Has(job))
        {
            // Not rendered yet: the end picture goes up at once and the clip is caught up after.
            var still = await builder.QuickStillAsync(job, stop)
                        ?? throw new InvalidOperationException($"die Animation «{job.Clip}» liess sich nicht rendern");
            output.ShowStill(still);
            OnWall = new NdiPicture(library.StillPathOf(job), false, DateTimeOffset.UtcNow.Ticks);
            builder.Rush(job);
            if (await SwitchedAsync(showScreen, ScreenFor(job)) is { } refused) throw new LedSwitchException(refused);
            return;
        }
        var (file, band) = await WallAsync(job, stop);
        await PlayAndHoldAsync(output, file, job.Clip, showScreen, stop, ScreenOf(job, band),
            templates.EndOf(job.Clip) == ClipEnd.Loop, band);
    }

    // Die eigene Bandenquelle bleibt leer, solange eine Animation laeuft: was zu ihrem Bild
    // gehoert, ist schon darin, und zwei Wege zur selben Flaeche liefen in der Halle
    // auseinander. Die Bande aus einem Schritt («led.bande») bleibt davon unberuehrt.
    async Task ClearBandAsync()
    {
        try { await band.ClearAsync(); }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            log.LogWarning("Die Bande liess sich nicht leeren: {Message}", e.Message);
        }
    }

    NdiOutput Ready()
    {
        if (!Enabled || _output is not { } output)
            throw new InvalidOperationException("die NDI-Ausgabe des Agenten läuft nicht");
        if (!CanSwitch)
            throw new InvalidOperationException($"es fehlt eine LED-Vorlage für die NDI-Ausgabe ({string.Join(", ", ScreenPlaylists.All)})");
        return output;
    }

    // What is running on the wall, so a sequence can wait for it instead of for a number
    // somebody had to guess. A still picture has no end, so it is done the moment it is up.
    public Task Content { get; private set; } = Task.CompletedTask;

    // Plays a file once and leaves its last frame standing until the next LED action. Eine
    // Schlaufe spielt danach weiter, bis die nächste LED-Aktion kommt; `Content` bleibt der
    // erste Durchgang, damit ein «warten.inhalt» davon nicht ewig steht.
    async Task PlayAndHoldAsync(NdiOutput output, string file, string label, Func<string, Task> showScreen, CancellationToken stop, string? screen = null, bool loop = false, bool whole = true)
    {
        await output.PrepareAsync(file, whole, stop);
        OnWall = new NdiPicture(file, true, DateTimeOffset.UtcNow.Ticks);
        var fault = await SwitchedAsync(showScreen, screen);
        var first = Task.Run(async () =>
        {
            try { await output.PlayAsync(file, whole, CancellationToken.None); }
            catch (Exception e) { log.LogWarning("{Label} brach ab: {Message}", label, e.Message); }
        });
        Content = first;
        if (loop)
        {
            var running = new CancellationTokenSource();
            lock (_gate) _running = running;
            _ = Task.Run(() => RepeatAsync(output, file, label, whole, first, running));
        }
        if (fault is not null) throw new LedSwitchException(fault);
    }

    async Task RepeatAsync(NdiOutput output, string file, string label, bool whole, Task first, CancellationTokenSource running)
    {
        try
        {
            await first;
            while (!running.IsCancellationRequested)
            {
                await output.PrepareAsync(file, whole, running.Token);
                await output.PlayAsync(file, whole, running.Token);
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception e) { log.LogWarning("{Label} brach ab: {Message}", label, e.Message); }
        finally { Done(running); }
    }

    // Switches the wall to the agent's own source and keeps a refusal instead of throwing it:
    // the picture runs either way, and the switch cancels whatever held a token before.
    async Task<Exception?> SwitchedAsync(Func<string, Task> showScreen, string? screen = null)
    {
        try
        {
            await showScreen(screen ?? LiveScreen);
            return null;
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            return e;
        }
    }

    // Ein Glied der Abfolge. Es haengt an einer eigenen Marke, damit «naechstes Stueck» nur
    // dieses abbricht und die Schlaufe danach mit dem naechsten weiterlaeuft.
    async Task PartAsync(NdiOutput output, (string Name, string? Clip, NdiFrame? Still, string? Picture, bool Whole) part, TimeSpan hold, CancellationTokenSource running)
    {
        using var step = CancellationTokenSource.CreateLinkedTokenSource(running.Token);
        lock (_gate) _step = step;
        try
        {
            if (part.Clip is { Length: > 0 } file)
            {
                await output.PrepareAsync(file, part.Whole, step.Token);
                OnWall = new NdiPicture(file, true, DateTimeOffset.UtcNow.Ticks);
                await output.PlayAsync(file, part.Whole, step.Token);
                return;
            }
            if (part.Still is not { } frame) return;
            output.ShowStill(frame);
            OnWall = new NdiPicture(part.Picture ?? part.Name, false, DateTimeOffset.UtcNow.Ticks);
            await Task.Delay(hold, step.Token);
        }
        catch (OperationCanceledException) when (!running.IsCancellationRequested) { }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            // Ein Stueck, das sich nicht abspielen laesst, nimmt nicht die ganze Schlaufe mit.
            // Sie laeuft mit den uebrigen weiter, und der Fehler steht im Protokoll.
            log.LogWarning("«{Name}» liess sich nicht zeigen: {Message}", part.Name, e.Message);
            await Task.Delay(TimeSpan.FromSeconds(1), running.Token);
        }
        finally { lock (_gate) if (_step == step) _step = null; }
    }

    // Zum naechsten Glied der laufenden Abfolge: dieselbe Taste, die das naechste Musikstueck
    // holt, holt auch das naechste Bild. Laeuft keine Abfolge, geschieht nichts.
    public bool Skip()
    {
        CancellationTokenSource? step;
        lock (_gate) step = _step;
        if (step is null) return false;
        try { step.Cancel(); }
        catch (ObjectDisposedException) { return false; }
        return true;
    }

    // A sequence of media that repeats until the next LED action: the pause loop. The loop outlives
    // the key press, so it hangs on its own token instead of the one the key run carries.
    public async Task ShowLoopAsync(IReadOnlyList<LoopPart> wanted, int holdMs, Func<string, Task> showScreen, CancellationToken stop)
    {
        var output = Ready();
        if (wanted.Count == 0) throw new InvalidOperationException("die Abfolge enthält kein Medium");

        // Jedes Stueck der Abfolge ist das ganze Hallenbild: Screen und zugehoerige Bande in
        // einem. Welche Bande dazugehoert, steht im Backoffice, und ob zwei Bilder ein Standbild
        // oder ein Clip ergeben, entscheidet das Material. Eine Animation bringt beide Flaechen
        // schon mit; sie wird nachgezogen, wenn sie noch nicht gerendert ist, und die Schlaufe
        // laeuft solange ohne sie weiter.
        var items = new List<(string Name, string? Clip, NdiFrame? Still, string? Picture, bool Whole)>();
        var withBand = false;
        foreach (var part in wanted)
        {
            if (part.Clip is { } job)
            {
                if (!library.Has(job)) { builder.Rush(job); continue; }
                var (file, eigene) = await WallAsync(job, stop);
                withBand |= eigene;
                items.Add((part.Name, file, null, library.StillPathOf(job), eigene));
                continue;
            }
            if (part.Medium is not { } medium) continue;
            if (medium.IsHtml)
            {
                items.Add((medium.Name, await pages.ClipAsync(medium, stop), null, null, true));
                continue;
            }
            var band = payload.BandFor(medium.Id);
            withBand |= band is not null;
            var pair = await pairs.OfAsync(medium, band, stop);
            items.Add((medium.Name, pair.Clip, pair.Still, pair.Picture, true));
        }
        if (items.Count == 0) throw new InvalidOperationException("von der Abfolge liegt noch kein Stück bereit");

        // Eine Abfolge laeuft auf einer Playlist. Bringt irgendein Stueck eine Bande mit, gilt
        // sie fuer alle, und was nur den Screen beschreibt, wird dafuer auf das Hallenbild
        // gelegt statt in der Ecke zu stehen.
        if (withBand)
            for (var i = 0; i < items.Count; i++)
                if (!items[i].Whole && items[i].Clip is { } screenOnly)
                    items[i] = items[i] with { Clip = await pairs.OnHallAsync(screenOnly, stop), Whole = true };

        CancelReturn();
        var fault = await SwitchedAsync(showScreen, Offered(ScreenPlaylists.Name(withBand, scoreboard: true)));
        var running = new CancellationTokenSource();
        lock (_gate) _running = running;
        _ = Task.Run(() => LoopAsync(output, items, holdMs, running));
        if (fault is not null) throw new LedSwitchException(fault);
    }

    // Die Werbeschlaufe: eine Spielerin nach der anderen, jede so lange, wie ihr Clip dauert,
    // und danach von vorn. Sie laeuft weiter, bis eine andere LED-Aktion sie abloest, darum
    // haengt sie an ihrem eigenen Token und nicht an dem des Tastendrucks.
    // Die Werbeschlaufe: eine Spielerin, dann die ganze Sponsorenschlaufe, dann die nächste
    // Spielerin. Beides zusammen ist eine Abfolge wie jede andere, darum geht sie denselben Weg.
    public Task ShowAdvertsAsync(IReadOnlyList<ClipJob> jobs, IReadOnlyList<LoopPart> between, int holdMs, Func<string, Task> showScreen, CancellationToken stop)
    {
        var ready = jobs.Where(library.Has).ToList();
        if (ready.Count == 0) throw new InvalidOperationException("Für die Werbeschlaufe liegt noch kein Clip bereit");
        var parts = new List<LoopPart>();
        foreach (var job in ready)
        {
            parts.Add(new LoopPart(job.Label, null, job));
            parts.AddRange(between);
        }
        return ShowLoopAsync(parts, holdMs, showScreen, stop);
    }

    async Task LoopAsync(NdiOutput output, List<(string Name, string? Clip, NdiFrame? Still, string? Picture, bool Whole)> items, int holdMs, CancellationTokenSource running)
    {
        var hold = TimeSpan.FromMilliseconds(Math.Clamp(holdMs, 1000, 600000));
        try
        {
            while (!running.IsCancellationRequested)
                foreach (var part in items)
                {
                    if (running.IsCancellationRequested) break;
                    await PartAsync(output, part, hold, running);
                }
        }
        catch (OperationCanceledException) { }
        catch (Exception e) { log.LogWarning("Abfolge brach ab: {Message}", e.Message); }
        finally
        {
            lock (_gate) if (_running == running) _running = null;
            running.Dispose();
        }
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
        CancelReturn();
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

// The picture runs on the agent's NDI output, but the wall was not switched to it.
public sealed class LedSwitchException(Exception fault) : Exception(fault.Message, fault);
