using RedAnts.Show.Agent.Animations;
using RedAnts.Show.Agent.Cloud;
using RedAnts.Show.Agent.Led;
using RedAnts.Show.Agent.Vmix;

namespace RedAnts.Show.Agent.Keys;

public sealed class KeyRunner(
    PayloadStore payload,
    LiveGame live,
    ShowStates states,
    VmixLink vmix,
    SednaLink led,
    ILogger<KeyRunner> log,
    LedAnimator? animator = null)
{
    public const string TitlePrefix = "title:";
    public const string LedPrefix = "led:";

    public event Action<MusicItem>? MusicRequested;
    public event Action? MusicStopped;
    public event Action<string>? MusicControl;
    public event Action? Changed;
    public event Action<string>? Failed;

    public string Shown { get; private set; } = "";

    long _tokens;
    long _shown;

    public string OnAir { get; private set; } = "";

    public string ShownSide { get; private set; } = "";

    public string LedOnAir { get; private set; } = "";

    public KeyContext TitleContext { get; private set; } = KeyContext.None;

    public string LedShown { get; private set; } = "";

    public KeyContext LedContext { get; private set; } = KeyContext.None;

    public const string SponsorImage = "ImgSponsor.Source";

    public int SponsorCount { get; private set; }

    public int SponsorIndex { get; private set; }

    OverlayTitle? _sponsorTitle;
    KeyContext _sponsorCtx = KeyContext.None;

    public async Task NextSponsorAsync(CancellationToken stop)
    {
        if (_sponsorTitle is not { } title || SponsorCount < 2 || !Offers(title)) return;
        var key = Templates.SponsorKey(_sponsorCtx.Player, payload.Game.Side(_sponsorCtx.Side), title.Kind);
        var index = SponsorIndex % SponsorCount + 1;
        if (payload.Hall.SponsorLogos.Logo(_sponsorCtx.Side, key, index) is not { } logo) return;
        await vmix.UpdateFieldAsync(title, SponsorImage, logo, stop);
        SponsorIndex = index;
        Changed?.Invoke();
    }

    void ForgetSponsors()
    {
        _sponsorTitle = null;
        SponsorCount = 0;
        SponsorIndex = 0;
    }

    public async Task RunAsync(IReadOnlyList<KeyStep> steps, KeyContext ctx, CancellationToken stop)
    {
        if (steps.Any(step => step.Action is KeyActions.LedStart or KeyActions.LedStop or KeyActions.LedMedium)) Interlocked.Increment(ref _ledActions);
        var shown = 0L;
        foreach (var step in steps)
        {
            if (stop.IsCancellationRequested) return;
            try { shown = await StepAsync(step, ctx, shown, stop); }
            catch (OperationCanceledException) { return; }
            catch (Exception e)
            {
                log.LogWarning("Befehl {Action} gescheitert: {Message}", step.Action, e.Message);
                Failed?.Invoke(e.Message);
            }
        }
    }

    public async Task HideAllAsync(CancellationToken stop)
    {
        if (vmix.Configured) await vmix.HideAllAsync(stop);
        Shown = "";
        ShownSide = "";
        OnAir = "";
        TitleContext = KeyContext.None;
        ForgetSponsors();
        states.Set(ShowStates.Overlay, "aus", "ausgeblendet");
        Changed?.Invoke();
    }

    public async Task<long> ShowTitleAsync(string kind, KeyContext ctx, CancellationToken stop)
    {
        if (payload.Hall.Title(kind) is not { } title)
        {
            log.LogWarning("Kein Einblender für {Kind} eingestellt", kind);
            return 0;
        }
        if (!Offers(title)) return 0;
        var values = title.Fields.ToDictionary(
            field => field.Key,
            field => Templates.Expand(field.Value, ctx, payload.Game, live, payload.Hall.Devices.ImageFolder, payload.Hall.SponsorLogos, kind),
            StringComparer.OrdinalIgnoreCase);
        await vmix.ShowTitleAsync(title, values, stop);
        Shown = kind;
        ShownSide = ctx.Side;
        OnAir = OnAirText(kind, ctx);
        TitleContext = ctx;
        _sponsorTitle = title;
        _sponsorCtx = ctx;
        SponsorCount = Templates.SponsorCount(ctx.Side, ctx.Player, payload.Game.Side(ctx.Side), payload.Hall.SponsorLogos, kind);
        SponsorIndex = SponsorCount > 0 ? 1 : 0;
        _shown = Interlocked.Increment(ref _tokens);
        states.Set(Scoreboard(kind) ? ShowStates.ClockVisible : ShowStates.Overlay, "an", kind);
        Changed?.Invoke();
        return _shown;
    }

    public Task HideTitleAsync(string kind, CancellationToken stop) => HideTitleAsync(kind, 0, stop);

    public async Task HideTitleAsync(string kind, long shown, CancellationToken stop)
    {
        if (payload.Hall.Title(kind) is not { } title || !Offers(title)) return;
        if (shown != 0 && shown != _shown) return;
        await vmix.HideTitleAsync(title, stop);
        if (Shown == kind) { Shown = ""; ShownSide = ""; OnAir = ""; TitleContext = KeyContext.None; ForgetSponsors(); }
        states.Set(Scoreboard(kind) ? ShowStates.ClockVisible : ShowStates.Overlay, "aus", kind);
        Changed?.Invoke();
    }

    public const string PlayerPlaylist = "spielerin";
    public const string NumberPlaylist = "tor";
    public const string AssistPlaylist = "assist";
    public const string EntryPlaylist = "einlauf";
    public const string GoalEvent = "goal";

    public async Task LedAsync(string playlist, KeyContext ctx, CancellationToken stop)
    {
        if (!payload.Hall.Offers.Led) return;
        animator?.CancelReturn();
        var name = playlist.StartsWith(LedPrefix, StringComparison.OrdinalIgnoreCase) ? playlist[LedPrefix.Length..] : playlist;
        if (payload.Hall.LedCommand(name) is not { Length: > 0 } command)
        {
            log.LogWarning("Keine LED-Vorlage für {Event}", name);
            return;
        }
        await led.SendAsync(Templates.Expand(command, ctx, payload.Game, live), stop);
        LedOnAir = ctx.Player is { } player ? $"{name}\n{player.Display} {player.Name}" : name;
        LedShown = name;
        LedContext = ctx;
        states.Set(ShowStates.Led, "läuft", name);
        if (name.Equals("sponsoren", StringComparison.OrdinalIgnoreCase)) states.Set(ShowStates.Sponsors, "an", name);
        Changed?.Invoke();
    }

    public const string StopPlaylist = "stopp";

    void Queued(KeyContext ctx)
    {
        LedOnAir = ctx.Player is { } player ? $"{LedAnimator.LiveScreen}\n{player.Display} {player.Name}" : LedAnimator.LiveScreen;
        LedShown = LedAnimator.LiveScreen;
        LedContext = ctx;
        states.Set(ShowStates.Led, "läuft", LedAnimator.LiveScreen);
        Changed?.Invoke();
    }

    public async Task LedStopAsync(CancellationToken stop)
    {
        Interlocked.Increment(ref _ledActions);
        if (!payload.Hall.Offers.Led) return;
        animator?.CancelReturn();
        if (payload.Hall.LedCommand(StopPlaylist) is { Length: > 0 } command) await led.SendAsync(command, stop);
        LedOnAir = "";
        LedShown = "";
        LedContext = KeyContext.None;
        states.Set(ShowStates.Led, "aus", "gestoppt");
        states.Set(ShowStates.Sponsors, "aus", "gestoppt");
        Changed?.Invoke();
    }

    public Task LedBackToGameAsync(CancellationToken stop)
    {
        Interlocked.Increment(ref _ledActions);
        return BackToGameAsync(stop);
    }

    async Task BackToGameAsync(CancellationToken stop)
    {
        if (!payload.Hall.Offers.Led) return;
        if (payload.Hall.LedCommand(StopPlaylist) is { Length: > 0 } clear) await led.SendAsync(clear, stop);
        states.Set(ShowStates.Sponsors, "aus", "PANIC");
        var screen = payload.Hall.Screen;
        if (payload.Hall.LedCommand(screen) is not { Length: > 0 })
        {
            log.LogWarning("Keine LED-Vorlage für das Standardbild {Event}", screen);
            LedOnAir = "";
            LedShown = "";
            LedContext = KeyContext.None;
            states.Set(ShowStates.Led, "aus", "PANIC");
            Changed?.Invoke();
            return;
        }
        await LedAsync(screen, KeyContext.None, stop);
    }

    public static readonly TimeSpan GoalLength = TimeSpan.FromSeconds(9);

    DateTimeOffset _goalUntil;
    long _ledActions;

    public Task ShowPlayerOnLedAsync(KeyContext ctx, CancellationToken stop)
    {
        Interlocked.Increment(ref _ledActions);
        if (ctx.Event.Equals(GoalEvent, StringComparison.OrdinalIgnoreCase) && ctx.Player is not null)
            _goalUntil = DateTimeOffset.UtcNow + GoalLength;
        return PlayerLedAsync(PlayerLed(ctx.Event), ctx, stop);
    }

    // A clip of the whole team (the opponent's own goal); there is no older LED way for it.
    public async Task ShowTeamOnLedAsync(KeyContext ctx, CancellationToken stop)
    {
        Interlocked.Increment(ref _ledActions);
        if (!payload.Hall.Offers.Led) return;
        if (!await AnimateAsync(ctx with { Player = null }, stop))
            Fail($"Für «{ctx.Event}» liegt noch kein Clip bereit, bitte die fehlenden Clips erzeugen");
    }

    public Task ShowAssistOnLedAsync(KeyContext ctx, CancellationToken stop)
    {
        var wait = _goalUntil - DateTimeOffset.UtcNow;
        if (wait <= TimeSpan.Zero) return AssistAsync(ctx, stop);
        var actions = Interlocked.Read(ref _ledActions);
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(wait, stop);
                if (Interlocked.Read(ref _ledActions) == actions) await AssistAsync(ctx, stop);
            }
            catch (OperationCanceledException) { }
            catch (Exception e) { Fail($"Assist ging nicht an die LED-Wand: {e.Message}"); }
        });
        return Task.CompletedTask;
    }

    Task AssistAsync(KeyContext ctx, CancellationToken stop) =>
        PlayerLedAsync(Offered(AssistPlaylist, PlayerPlaylist, EntryPlaylist), ctx, stop);

    public async Task ShowGuestLogoOnLedAsync(KeyContext ctx, CancellationToken stop)
    {
        Interlocked.Increment(ref _ledActions);
        if (!payload.Hall.Offers.Led) return;
        var team = payload.Game.Side(ctx.Side);
        if (GuestTeams.EventOf(team) is not { } playlist)
        {
            log.LogWarning("Keine LED-Vorlage für den Gast {Team}", team.LongName);
            return;
        }
        try { await LedAsync(playlist, ctx, stop); }
        catch (Exception e)
        {
            log.LogWarning("Das Gastlogo ging nicht an die LED-Wand: {Message}", e.Message);
            Failed?.Invoke(e.Message);
        }
    }

    string PlayerLed(string occasion) =>
        Offered(PlayerPlaylist, occasion.Equals(GoalEvent, StringComparison.OrdinalIgnoreCase) ? NumberPlaylist : EntryPlaylist);

    string Offered(params string[] names) =>
        names.FirstOrDefault(name => payload.Hall.LedCommand(name) is { Length: > 0 }) ?? "";

    public bool Animates => animator is { Enabled: true, Sending: true };

    public void NotePenalty(KeyContext ctx) => animator?.NotePenalty(ctx);

    async Task<bool> AnimateAsync(KeyContext ctx, CancellationToken stop)
    {
        if (animator is null) return false;
        try
        {
            return await animator.TryShowAsync(ctx, screen => LedAsync(screen, ctx, stop), () => BackToGameAsync(CancellationToken.None), stop,
                afterRunning: ctx.Event.Equals(AssistPlaylist, StringComparison.OrdinalIgnoreCase), started: () => Queued(ctx));
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            log.LogWarning("Animation ging nicht an die LED-Wand: {Message}", e.Message);
            Failed?.Invoke(e.Message);
            return false;
        }
    }

    // A picture or clip from the LED media: it stays on the wall until the next LED action or a reset.
    async Task MediumAsync(string? target, KeyContext ctx, CancellationToken stop)
    {
        if (!payload.Hall.Offers.Led) return;
        var id = target is { Length: > 0 } t && t.StartsWith(KeyActions.MediumPrefix, StringComparison.OrdinalIgnoreCase)
            ? t[KeyActions.MediumPrefix.Length..]
            : target ?? "";
        if (payload.MediumOf(id) is not { } medium)
        {
            Fail($"LED-Medium «{id}» ist nicht (mehr) erfasst");
            return;
        }
        if (animator is null)
        {
            Fail("LED-Medien brauchen die NDI-Ausgabe des Agenten");
            return;
        }
        try
        {
            await animator.ShowMediumAsync(medium, screen => LedAsync(screen, ctx, stop), stop);
            states.Set(ShowStates.Led, "läuft", medium.Name);
            Changed?.Invoke();
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            Fail($"«{medium.Name}» ging nicht an die LED-Wand: {e.Message}");
        }
    }

    void Fail(string message)
    {
        log.LogWarning("{Message}", message);
        Failed?.Invoke(message);
    }

    async Task PlayerLedAsync(string playlist, KeyContext ctx, CancellationToken stop)
    {
        if (!payload.Hall.Offers.Led || ctx.Player is null) return;
        if (await AnimateAsync(ctx, stop)) return;
        if (playlist.Length == 0) return;
        if (!ctx.Side.Equals(payload.Game.OwnSide(payload.Hall.TeamId), StringComparison.OrdinalIgnoreCase)) return;
        if (ctx.Player.Number <= 0)
        {
            log.LogWarning("{Name} hat keine Rückennummer, auf der LED-Wand bleibt sie aus", ctx.Player.Name);
            return;
        }
        try { await LedAsync(playlist, ctx, stop); }
        catch (Exception e)
        {
            log.LogWarning("Spielerin ging nicht an die LED-Wand: {Message}", e.Message);
            Failed?.Invoke(e.Message);
        }
    }

    public DateTime KeyMusicAt { get; private set; } = DateTime.MinValue;

    public void PlayMusic(string? musicId) => PlayMusic(musicId, false);

    public void PlayMusic(string? musicId, bool automatic)
    {
        if (!payload.Hall.Offers.Sound) return;
        if (payload.MusicOf(musicId) is not { } music)
        {
            log.LogWarning("Musik-Befehl {Id} ist nicht eingestellt", musicId);
            return;
        }
        states.Set(ShowStates.Music, "läuft", music.Name);
        if (!automatic) KeyMusicAt = DateTime.Now;
        MusicRequested?.Invoke(music);
    }

    public void StopMusic()
    {
        MusicStopped?.Invoke();
        states.Set(ShowStates.Music, "aus", "gestoppt");
        Changed?.Invoke();
    }

    public void Control(string what)
    {
        MusicControl?.Invoke(what);
        if (what == "fade") states.Set(ShowStates.Music, "aus", "ausgeblendet");
        Changed?.Invoke();
    }

    private bool Offers(OverlayTitle title) =>
        payload.Hall.Offers.Vmix && (vmix.Configured || Warn(title));

    private bool Warn(OverlayTitle title)
    {
        log.LogWarning("vMix ist für diese Halle nicht eingerichtet, {Kind} bleibt aus", title.Kind);
        return false;
    }

    private static bool Scoreboard(string kind) => kind.Equals("scoreboard", StringComparison.OrdinalIgnoreCase);

    private async Task<long> StepAsync(KeyStep step, KeyContext ctx, long shown, CancellationToken stop)
    {
        switch (step.Action)
        {
            case KeyActions.MusicPlay:
                PlayMusic(step.Target);
                break;
            case KeyActions.MusicStop:
                StopMusic();
                break;
            case KeyActions.MusicFade:
                Control("fade");
                break;
            case KeyActions.VmixText:
                shown = await ShowTitleAsync(step.Target is { Length: > 0 } named ? KindOf(named) : "message", ctx with
                {
                    Text = step.Text.Length > 0 ? step.Text : ctx.Text,
                }, stop);
                break;
            case KeyActions.VmixShow:
                shown = await ShowTitleAsync(KindOf(step.Target), ctx with
                {
                    Side = step.Side.Length > 0 ? step.Side : ctx.Side,
                    Event = step.Event ?? ctx.Event,
                    Text = step.Text.Length > 0 ? step.Text : ctx.Text,
                }, stop);
                break;
            case KeyActions.VmixHide:
                if (step.Target is null or "" or TitlePrefix + "*") await HideAllAsync(stop);
                else await HideTitleAsync(KindOf(step.Target), shown, stop);
                break;
            case KeyActions.LedStart:
                await LedAsync(step.Target ?? "", ctx, stop);
                break;
            case KeyActions.LedStop:
                await LedStopAsync(stop);
                break;
            case KeyActions.LedMedium:
                await MediumAsync(step.Target, ctx, stop);
                break;
            case KeyActions.Wait:
                await Task.Delay(Math.Clamp(step.Ms ?? 0, 0, 120000), stop);
                break;
            default:
                log.LogWarning("Unbekannter Befehl {Action}", step.Action);
                break;
        }
        return shown;
    }

    private static string OnAirText(string kind, KeyContext ctx)
    {
        var name = NameOf(kind, ctx.Event);
        return ctx.Player is { } player ? name + "\n" + player.Display + " " + player.Name : name;
    }

    private static string NameOf(string kind, string occasion) => kind switch
    {
        "player_event" => occasion.Equals("owngoal", StringComparison.OrdinalIgnoreCase) ? "Eigentor" : "Tor",
        "penalty" => "Strafe",
        "bestplayer" => "Best Player",
        "name" => "Spielerin",
        "starting6" => "Starting 6",
        "coach" => "Coach",
        "timeout" => "Timeout",
        "message" => "Meldung",
        "commentary" => "Kommentar",
        "referee" => "Schiedsrichter",
        "result" => "Resultat",
        "opener" => "Opener",
        "scoreboard" => "Scoreboard",
        "lineup_home" or "lineup_away" => "Aufstellung",
        _ => kind,
    };

    private static string KindOf(string? target) =>
        target is { Length: > 0 } text && text.StartsWith(TitlePrefix, StringComparison.OrdinalIgnoreCase)
            ? text[TitlePrefix.Length..]
            : target ?? "";
}
