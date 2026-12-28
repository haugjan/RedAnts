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
    Music.MusicWatch music,
    ILogger<KeyRunner> log,
    LedAnimator? animator = null,
    ClipCatalog? clips = null,
    LedBand? band = null, Light.Ma3Link? light = null)
{
    public const string TitlePrefix = "title:";
    public const string LedPrefix = "led:";

    public event Action<MusicItem, bool>? MusicRequested;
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
        // Dieselbe Grafik-Playlist noch einmal zu starten heisst, sie neu zu starten, und die
        // Halle zeigt dabei einen Moment lang ihr Grundbild. Bei diesen Playlists bringt das
        // nichts, denn das Bild kommt über NDI und nicht aus der Playlist: zwischen zwei
        // Spielerinnen der Kadervorstellung blitzte so das Spielbild auf.
        var schon = ScreenPlaylists.Is(name) && LedShown.Equals(name, StringComparison.OrdinalIgnoreCase);
        if (!schon) await led.SendAsync(Templates.Expand(command, ctx, payload.Game, live), stop);
        LedOnAir = ctx.Player is { } player ? $"{name}\n{player.Display} {player.Name}" : name;
        LedShown = name;
        LedContext = ctx;
        states.Set(ShowStates.Led, "läuft", name);
        if (name.Equals("sponsoren", StringComparison.OrdinalIgnoreCase)) states.Set(ShowStates.Sponsors, "an", name);
        Changed?.Invoke();
    }

    public const string StopPlaylist = "stopp";

    // Zurueck auf das Grundbild der Halle. Das Bild wegzunehmen, das der Agent gerade sendet,
    // gehoert dazu: eine Quelle, die weitersendet, ist eine laufende Animation, und die Halle
    // auf ihre Standard-Playlist zu schalten genuegt dann nicht. PANIC und die Taste «LED
    // stoppen» meinen beide genau das.
    public async Task LedHomeAsync(CancellationToken stop)
    {
        animator?.Black();
        if (band is not null) await band.ClearAsync();
        await LedBackToGameAsync(stop);
    }

    public async Task LedBackToGameAsync(CancellationToken stop)
    {
        if (!payload.Hall.Offers.Led) return;
        if (payload.Hall.LedCommand(StopPlaylist) is { Length: > 0 } clear) await led.SendAsync(clear, stop);
        states.Set(ShowStates.Sponsors, "aus", "Grundbild");
        var screen = payload.Hall.Screen;
        if (payload.Hall.LedCommand(screen) is not { Length: > 0 })
        {
            log.LogWarning("Keine LED-Vorlage für das Standardbild {Event}", screen);
            LedOnAir = "";
            LedShown = "";
            LedContext = KeyContext.None;
            states.Set(ShowStates.Led, "aus", "Grundbild");
            Changed?.Invoke();
            return;
        }
        await LedAsync(screen, KeyContext.None, stop);
    }

    public Task ShowPlayerOnLedAsync(KeyContext ctx, CancellationToken stop) =>
        PlayerLedAsync(PlayerLed(ctx.Event), ctx, stop);

    // A clip of the whole team (the opponent's own goal); there is no older LED way for it.
    public async Task ShowTeamOnLedAsync(KeyContext ctx, CancellationToken stop)
    {
        if (!payload.Hall.Offers.Led) return;
        if (!await AnimateAsync(ctx with { Player = null }, stop))
            Fail($"Für «{ctx.Event}» liegt noch kein Clip bereit, bitte die fehlenden Clips erzeugen");
    }

    public Task ShowAssistOnLedAsync(KeyContext ctx, CancellationToken stop) =>
        PlayerLedAsync(Offered(AssistPlaylist, PlayerPlaylist, EntryPlaylist), ctx, stop);

    public async Task ShowGuestLogoOnLedAsync(KeyContext ctx, CancellationToken stop)
    {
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
            return await animator.TryShowAsync(ctx, screen => LedAsync(screen, ctx, stop), () => LedBackToGameAsync(CancellationToken.None), stop);
        }
        catch (LedSwitchException e)
        {
            Failed?.Invoke($"Die Animation läuft, aber die Wand blieb auf ihrer Playlist: {e.Message}");
            return true;
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            log.LogWarning("Animation ging nicht an die LED-Wand: {Message}", e.Message);
            Failed?.Invoke(e.Message);
            return false;
        }
    }

    // A picture or clip from the LED media: it stays on the wall until the next LED action or a reset.
    // Waits for what is on the wall to finish. A still picture is done at once, and a clip that
    // never ends must not hold the whole sequence, so the wait has an upper bound either way.
    async Task WaitForContentAsync(int? longest, CancellationToken stop)
    {
        if (animator is null) return;
        var cap = TimeSpan.FromMilliseconds(Math.Clamp(longest ?? 120000, 1000, 600000));
        try { await animator.Content.WaitAsync(cap, stop); }
        catch (TimeoutException) { Fail($"Der Inhalt lief länger als {cap.TotalSeconds:0} Sekunden; die Abfolge geht weiter"); }
    }

    // The band is the hall's second surface: a picture stays on it until something replaces it,
    // and a step without a target takes the signal away so the hall's own loop returns.
    async Task BandAsync(string? target, CancellationToken stop)
    {
        if (band is null) return;
        var id = target is { Length: > 0 } t && t.StartsWith(KeyActions.MediumPrefix, StringComparison.OrdinalIgnoreCase)
            ? t[KeyActions.MediumPrefix.Length..]
            : target ?? "";
        if (id.Length == 0)
        {
            await band.ClearAsync();
            return;
        }
        if (payload.MediumOf(id) is not { } medium)
        {
            Fail($"LED-Medium «{id}» ist nicht (mehr) erfasst");
            return;
        }
        try
        {
            await band.ShowAsync(medium, stop);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            Fail($"«{medium.Name}» ging nicht auf die Bande: {e.Message}");
        }
    }

    // A clip that places no player, named directly by a step instead of by a game event.
    async Task AnimationAsync(string id, KeyContext ctx, CancellationToken stop)
    {
        if (clips?.Standalone(id) is not { } job)
        {
            Fail($"Die Animation «{id}» gibt es nicht oder sie braucht eine Spielerin");
            return;
        }
        if (animator is null)
        {
            Fail("Animationen brauchen die NDI-Ausgabe des Agenten");
            return;
        }
        try
        {
            await animator.ShowAnimationAsync(job, screen => LedAsync(screen, ctx, stop), stop);
        }
        catch (LedSwitchException e)
        {
            Fail($"«{id}» läuft, aber die Wand blieb auf ihrer Playlist: {e.Message}");
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            Fail($"«{id}» ging nicht an die LED-Wand: {e.Message}");
        }
    }

    async Task MediumAsync(string? target, KeyContext ctx, CancellationToken stop)
    {
        if (!payload.Hall.Offers.Led) return;
        if (target is { Length: > 0 } named && named.StartsWith(KeyActions.ClipPrefix, StringComparison.OrdinalIgnoreCase))
        {
            await AnimationAsync(named[KeyActions.ClipPrefix.Length..], ctx, stop);
            return;
        }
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
        }
        catch (LedSwitchException e)
        {
            Fail($"«{medium.Name}» läuft, aber die Wand blieb auf ihrer Playlist: {e.Message}");
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            Fail($"«{medium.Name}» ging nicht an die LED-Wand: {e.Message}");
            return;
        }
        states.Set(ShowStates.Led, "läuft", medium.Name);
        Changed?.Invoke();
    }

    // Ein Glied der Abfolge ist ein Medium oder eine Animation: «vorlage:gastro» neben einer
    // Kennung aus der Mediathek.
    List<LoopPart> Parts(string? target)
    {
        var parts = new List<LoopPart>();
        foreach (var id in KeyActions.LoopIds(target))
        {
            if (id.StartsWith(KeyActions.ClipPrefix, StringComparison.OrdinalIgnoreCase))
            {
                var name = id[KeyActions.ClipPrefix.Length..];
                if (clips?.Standalone(name) is { } job) parts.Add(new LoopPart(name, null, job));
                else Fail($"Die Animation «{name}» ist nicht erfasst");
                continue;
            }
            if (payload.MediumOf(id) is { } medium) parts.Add(new LoopPart(medium.Name, medium, null));
            else Fail($"LED-Medium «{id}» ist nicht (mehr) erfasst");
        }
        return parts;
    }

    async Task LoopAsync(string? target, int holdMs, KeyContext ctx, CancellationToken stop)
    {
        if (!payload.Hall.Offers.Led) return;
        var ids = KeyActions.LoopIds(target);
        if (ids.Count == 0)
        {
            Fail("Die Abfolge hat kein Medium");
            return;
        }
        var wanted = Parts(target);
        if (wanted.Count == 0) return;
        if (animator is null)
        {
            Fail("LED-Medien brauchen die NDI-Ausgabe des Agenten");
            return;
        }
        try
        {
            await animator.ShowLoopAsync(wanted, holdMs, screen => LedAsync(screen, ctx, stop), stop);
        }
        catch (LedSwitchException e)
        {
            Fail($"Die Abfolge läuft, aber die Wand blieb auf ihrer Playlist: {e.Message}");
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            Fail($"Die Abfolge ging nicht an die LED-Wand: {e.Message}");
            return;
        }
        states.Set(ShowStates.Led, "läuft", string.Join(", ", wanted.Select(m => m.Name)));
        Changed?.Invoke();
    }

    void Fail(string message)
    {
        log.LogWarning("{Message}", message);
        Failed?.Invoke(message);
    }

    // Die Werbeschlaufe laeuft waehrend des Spiels: jede Spielerin mit ihren Sponsoren, bis
    // die naechste LED-Aktion kommt.
    // Die Werbeschlaufe zeigt eine Spielerin nach der anderen, und dazwischen laeuft, was die
    // Taste als Schlaufe mitgibt: die ganze Sponsorenrunde zwischen zwei Spielerinnen.
    async Task AdvertsAsync(string? between, int holdMs, KeyContext ctx, CancellationToken stop)
    {
        if (!payload.Hall.Offers.Led || clips is null || animator is null) return;
        try
        {
            await animator.ShowAdvertsAsync(clips.Adverts(), Parts(between), holdMs, screen => LedAsync(screen, ctx, stop), stop);
        }
        catch (LedSwitchException e)
        {
            Fail($"Die Werbeschlaufe läuft, aber die Wand blieb auf ihrer Playlist: {e.Message}");
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            Fail($"Die Werbeschlaufe ging nicht an die LED-Wand: {e.Message}");
        }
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
        if (payload.MusicOf(musicId) is not { } track)
        {
            log.LogWarning("Musik-Befehl {Id} ist nicht eingestellt", musicId);
            return;
        }
        states.Set(ShowStates.Music, "läuft", track.Name);
        if (!automatic) KeyMusicAt = DateTime.Now;
        // Erst merken, dann bitten: das Bord spielt und meldet zurück, und bis seine Meldung da
        // ist, vergeht ein Augenblick. Ohne diese Zeile wäre «warten.musik» im selben Atemzug
        // schon fertig und der nächste Schritt liefe los, bevor der erste Ton da ist.
        music.Note(track.Name);
        MusicRequested?.Invoke(track, automatic);
    }

    public void StopMusic()
    {
        music.Note("");
        MusicStopped?.Invoke();
        states.Set(ShowStates.Music, "aus", "gestoppt");
        Changed?.Invoke();
    }

    public void Control(string what)
    {
        // «Nächstes Stück» meint beides: das nächste Lied und, wenn eine Abfolge läuft, das
        // nächste Bild darin. Wer die Sponsorenschlaufe weiterdrücken will, soll dafür keine
        // zweite Taste suchen müssen.
        if (what == "next") animator?.Skip();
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

    private static bool Scoreboard(string kind) => VmixScoreboard.Is(kind);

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
                shown = await ShowTitleAsync(step.Target is { Length: > 0 } named ? KindOf(named) : "message", ctx with { Text = step.Text.Length > 0 ? step.Text : ctx.Text }, stop);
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
                await LedHomeAsync(stop);
                break;
            case KeyActions.LedMedium:
                await MediumAsync(step.Target, ctx, stop);
                break;
            case KeyActions.LedBand:
                await BandAsync(step.Target, stop);
                break;
            case KeyActions.LedLoop:
                await LoopAsync(step.Target, step.Ms ?? KeyActions.LoopHoldMs, ctx, stop);
                break;
            case KeyActions.LedAdverts:
                await AdvertsAsync(step.Target, step.Ms ?? KeyActions.LoopHoldMs, ctx, stop);
                break;
            case Light.LightActions.Command or Light.LightActions.Reset:
                if (light is not null && await light.RunAsync(step.Action, step.Text, stop)) Changed?.Invoke();
                break;
            case KeyActions.Wait:
                await Task.Delay(Math.Clamp(step.Ms ?? 0, 0, 120000), stop);
                break;
            case KeyActions.WaitForContent:
                await WaitForContentAsync(step.Ms, stop);
                break;
            case KeyActions.WaitForMusic:
                await music.IdleAsync(TimeSpan.FromMilliseconds(Math.Clamp(step.Ms ?? 600000, 1000, 1800000)), stop);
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
