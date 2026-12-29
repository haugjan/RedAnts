using RedAnts.Show.Agent.Animations;
using RedAnts.Show.Agent.Cloud;
using RedAnts.Show.Agent.Keys;
using RedAnts.Show.Agent.Led;

namespace RedAnts.Show.Agent.Deck;

public sealed record DeckSlot(int Number, string Label, string? ImageKey, int Color, int TextColor, bool Pressable, Func<Task>? Press, bool Active = false, string? MusicId = null, string Symbol = "", string Subtitle = "", string Top = "");

public sealed class Deck
{
    static readonly TimeSpan GoalWindow = TimeSpan.FromSeconds(25);
    static readonly TimeSpan FaultShown = TimeSpan.FromSeconds(20);

    const int CPanic = 0xFF0000;
    const int CBack = 0x1E7B34;
    const int CNeutral = 0x555555;
    const int CEmpty = 0x000000;
    const int CWhite = 0xFFFFFF;
    const int CActive = 0xFFD400;
    const int CHead = 0x1A1A1A;
    const int CHome = 0xFF7C80;
    const int CAway = 0xA6C9EC;
    const int CAssist = 0xFF8C1A;
    const string TopScorerLabel = Game.TopScorerLabel;

    readonly PayloadStore _payload;
    readonly LiveGame _live;
    readonly ShowStates _states;
    readonly KeyRunner _runner;
    readonly TabSession? _tabs;
    readonly ILogger<Deck> _log;
    readonly object _gate = new();
    readonly Dictionary<string, List<Step>> _trail = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, Flow> _flow = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, Player> _scorers = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, (Player Player, string Penalty)> _penalized = new(StringComparer.OrdinalIgnoreCase);

    // Welche Befehlsfolge gerade läuft. Ein Ablauf mit Wartezeiten läuft weiter, nachdem die
    // Taste losgelassen ist, und ohne diese Spur sähe man auf dem Deck nicht, dass etwas läuft.
    readonly HashSet<string> _steps = new(StringComparer.OrdinalIgnoreCase);

    CancellationTokenSource? _run;

    // Welche Taste das Bild auf die Wand gelegt hat. Sie bleibt markiert, solange es dort
    // steht, und ein zweiter Druck nimmt es wieder weg.
    string _scene = "";

    // Welche Taste das laufende Stück angeworfen hat. Zwei Abläufe können mit demselben Stück
    // beginnen, etwa beide Pausen mit der LIDL-Durchsage; dann leuchtet nur der, der läuft.
    string _musicFrom = "";

    TaskCompletionSource<bool> _changed = new(TaskCreationOptions.RunContinuationsAsynchronously);
    string _music = "";
    long _musicOrder;
    string _control = "";
    long _controlOrder;
    string _player = "";
    string? _fault;
    DateTimeOffset _faultAt;

    public Deck(PayloadStore payload, LiveGame live, ShowStates states, KeyRunner runner, ILogger<Deck> log, TabSession? tabs = null)
    {
        _tabs = tabs;
        if (tabs is not null) tabs.Changed += Restart;
        _payload = payload;
        _live = live;
        _states = states;
        _runner = runner;
        _log = log;
        payload.Changed += Bump;
        states.Changed += Bump;
        runner.Changed += Bump;
        runner.MusicRequested += NoteMusic;
        runner.MusicStopped += () => NoteMusic(null, false);
        runner.MusicControl += NoteControl;
        runner.Failed += NoteFault;
        live.Changed += Bump;
    }

    public long Version { get; private set; } = 1;

    public IReadOnlyList<string> Decks =>
        _payload.Hall.Decks is { Count: > 0 } decks ? decks.Select(d => d.Id).ToList() : [];

    public DeckLayout? Layout(string deckId) => _tabs?.Variant(deckId) ?? _payload.Hall.DeckOf(deckId);

    void Restart()
    {
        lock (_gate)
        {
            _trail.Clear();
            _flow.Clear();
        }
        Bump();
    }

    public string Resolve(string? deckId) => _payload.Hall.ResolveDeck(deckId);

    public string? RecentFault =>
        _fault is { } fault && DateTimeOffset.UtcNow - _faultAt < FaultShown ? fault : null;

    void NoteFault(string message)
    {
        lock (_gate)
        {
            _fault = message;
            _faultAt = DateTimeOffset.UtcNow;
        }
        Bump();
    }

    public string MusicId => _music;

    public long MusicOrder => _musicOrder;

    public string ControlWanted => _control;

    public long ControlOrder => _controlOrder;

    public bool PlayedBy(string board) => _player.Length == 0 || _player == board;

    public void Claim(string board) => _player = board;

    public void NoteFromBoard(string? musicId)
    {
        if (_payload.MusicOf(musicId) is not { } music) return;
        EndRun();
        lock (_gate) _musicFrom = "";
        if (string.Equals(_music, music.Id, StringComparison.OrdinalIgnoreCase)) _runner.Control("fade");
        else
        {
            NoteMusic(music, false);
            _states.Set(ShowStates.Music, "läuft", "Bord");
        }
    }

    public void NoteControl(string what)
    {
        lock (_gate)
        {
            _control = what;
            _controlOrder++;
            if (what is "fade" or "stop") { _music = ""; _musicFrom = ""; }
        }
        Bump();
    }

    public void NoteMusic(MusicItem? music, bool automatic)
    {
        lock (_gate)
        {
            _music = music?.Id ?? "";
            _musicOrder++;
            if (music is null) _musicFrom = "";
        }
        Bump();
    }

    public async Task<bool> WaitAsync(long since, TimeSpan timeout, CancellationToken stop)
    {
        Task<bool> waiter;
        lock (_gate)
        {
            if (Version != since) return true;
            waiter = _changed.Task;
        }
        var done = await Task.WhenAny(waiter, Task.Delay(timeout, stop));
        return done == waiter;
    }

    public object View(string deckId)
    {
        var deck = Layout(deckId);
        var page = CurrentPage(deckId);
        return new
        {
            version = Version,
            deck = deckId,
            page = page?.Id ?? "",
            title = Title(deckId),
            columns = deck?.Columns ?? 0,
            rows = deck?.Rows ?? 0,
            panic = deck?.Panic ?? 0,
            back = deck?.Back ?? 0,
            slots = Slots(deckId).Select(s => new
            {
                number = s.Number,
                label = s.Label,
                image = s.ImageKey,
                color = s.TextColor,
                bgcolor = s.Color,
                pressable = s.Pressable,
                active = s.Active,
                music = s.MusicId,
                symbol = s.Symbol,
                subtitle = s.Subtitle,
                top = s.Top,
            }).ToArray(),
            live = Live(),
            states = _states.All,
        };
    }

    object Live() => new
    {
        music = _music,
        musicOrder = _musicOrder,
        control = _control,
        controlOrder = _controlOrder,
        time = _live.Time,
        period = _live.Period,
        periodLabel = _live.PeriodLabel,
        home = _live.HomeScore,
        away = _live.AwayScore,
        running = _live.ClockRunning,
        clock = _live.ClockLive,
        spectators = _payload.Game.Spectators,
    };

    public string Title(string deckId)
    {
        if (_flow.TryGetValue(deckId, out var flow) && flow.Kind != FlowKind.None) return flow.Title;
        if (Trail(deckId).LastOrDefault() is { Title.Length: > 0 } step) return step.Title;
        return CurrentPage(deckId)?.Name ?? Layout(deckId)?.Name ?? deckId;
    }

    public IReadOnlyList<DeckSlot> Slots(string deckId)
    {
        var deck = Layout(deckId);
        if (deck is null) return [];
        var builder = new Builder(deck.Columns, deck.Rows, _tabs?.Icons ?? true);
        var flow = _flow.TryGetValue(deckId, out var current) ? current : Flow.None;

        if (flow.Kind is FlowKind.Players or FlowKind.LedPlayers) Players(builder, deck, deckId, flow);
        else if (flow.Kind == FlowKind.LedMenu) LedMenu(builder, deck, deckId, flow);
        else if (flow.Kind == FlowKind.Penalty) Penalty(builder, deck, deckId, flow);
        else if (flow.Kind == FlowKind.Starting6) Starting6(builder, deck, deckId, flow);
        else if (flow.Kind == FlowKind.Spectators) Spectators(builder, deck, deckId);
        else Configured(builder, deck, deckId);

        Fixed(builder, deck, deckId, flow);
        builder.Fill(CEmpty);
        return builder.ToSlots();
    }

    public Task<string?> PressAsync(string deckId, int number)
    {
        var deck = Layout(deckId);
        if (deck is null) return Task.FromResult<string?>("Dieses Deck gibt es nicht");
        var slot = Slots(deckId).FirstOrDefault(s => s.Number == number);
        if (slot is null) return Task.FromResult<string?>($"Taste {number} gibt es nicht");
        if (!slot.Pressable || slot.Press is null) return Task.FromResult<string?>(null);
        _log.LogInformation("Deck {Deck}/{Page}: {Label}", deckId, Title(deckId), slot.Label.Replace('\n', ' '));
        EndRun();
        return Run(slot.Press);
    }

    // Eine Taste nach der anderen. Ein neuer Druck beendet den Ablauf, der noch läuft: sonst
    // wartet die alte Folge weiter auf ihre Musik, bleibt auf dem Deck gelb und schickt die
    // Wand irgendwann mitten im neuen Bild auf das Grundbild zurück.
    public void EndRun()
    {
        CancellationTokenSource? running;
        lock (_gate) { running = _run; _run = null; }
        if (running is null) return;
        try { running.Cancel(); }
        catch (ObjectDisposedException) { }
    }

    CancellationTokenSource NewRun()
    {
        EndRun();
        var fresh = new CancellationTokenSource();
        lock (_gate) _run = fresh;
        return fresh;
    }

    async Task<string?> Run(Func<Task> press)
    {
        try
        {
            await press();
            return null;
        }
        catch (Exception e)
        {
            _log.LogWarning("Taste gescheitert: {Message}", e.Message);
            NoteFault(e.Message);
            return e.Message;
        }
    }

    public async Task PanicAsync(CancellationToken stop)
    {
        lock (_gate)
        {
            _trail.Clear();
            _flow.Clear();
        }
        EndRun();
        lock (_gate) _scene = "";
        _runner.StopMusic();
        await Safe(() => _runner.HideAllAsync(stop));
        await Safe(() => Task.WhenAll(_runner.LedHomeAsync(stop), _runner.RunAsync([new KeyStep(Light.LightActions.Reset)], KeyContext.None, stop)));
        _states.Set(ShowStates.AutoBreakMusic, "aus", "PANIC");
        Bump();
    }

    async Task Quietly(Func<Task> work)
    {
        try { await work(); }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            _log.LogWarning("Livestream-Titel ging nicht: {Message}", e.Message);
            NoteFault($"Livestream: {e.Message}");
        }
    }

    async Task Safe(Func<Task> work)
    {
        try { await work(); }
        catch (Exception e) { _log.LogWarning("PANIC: {Message}", e.Message); }
    }

    async Task Reported(string what, Func<Task> work)
    {
        try { await work(); }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            _log.LogWarning("{What} zurücksetzen ging nicht: {Message}", what, e.Message);
            NoteFault($"{what}: {e.Message}");
        }
    }

    public Task MusicControlAsync(string what)
    {
        switch (what)
        {
            case "stop": _runner.StopMusic(); break;
            case "fade": _runner.Control("fade"); break;
            case "next": _runner.Control("next"); break;
            case "previous": _runner.Control("previous"); break;
            case "pause": _runner.Control("pause"); break;
        }
        return Task.CompletedTask;
    }

    public void GoHome(string deckId) => Home(deckId);

    // Eine Musiktaste bringt kein Bild mit. Laeuft eines, ist seine Szene mit dem neuen Stueck
    // vorbei: der Wartesong zwischen zwei Auftritten gehoert zum leeren Grundbild und nicht
    // zur Werbung, die noch auf der Wand steht.
    public async Task ToggleMusicAsync(string? musicId)
    {
        if (_payload.MusicOf(musicId) is not { } music) return;
        var lief = _scene.Length > 0;
        if (string.Equals(_music, music.Id, StringComparison.OrdinalIgnoreCase)) _runner.Control("fade");
        else _runner.PlayMusic(music.Id);
        if (!lief) return;
        lock (_gate) _scene = "";
        EndRun();
        await Safe(() => _runner.LedHomeAsync(CancellationToken.None));
        Bump();
    }

    DeckPage? CurrentPage(string deckId)
    {
        var deck = Layout(deckId);
        if (deck is null) return null;
        var id = Trail(deckId).LastOrDefault()?.PageId ?? DeckPage.HomeId;
        return deck.Page(id) ?? deck.Home;
    }

    List<Step> Trail(string deckId)
    {
        lock (_gate) return _trail.TryGetValue(deckId, out var steps) ? [.. steps] : [];
    }

    void Configured(Builder builder, DeckLayout deck, string deckId)
    {
        var page = CurrentPage(deckId);
        if (page is null) return;
        if (_tabs is { Available: true, Active: false } && page.IsHome)
            builder.Label(Enumerable.Range(1, deck.Count).First(n => n != deck.Panic), "Bord\nstarten", CNeutral);
        foreach (var key in page.Keys)
        {
            if (deck.Reserved(key.Number, page.IsHome) || key.IsEmpty) continue;
            Key(builder, deck, deckId, key);
        }
    }

    void Key(Builder builder, DeckLayout deck, string deckId, DeckKey key)
    {
        if (!Offered(key)) return;
        var color = Rgb(key.Color);
        switch (key.Kind)
        {
            case KeyKinds.Music:
                var music = _payload.MusicOf(key.MusicId);
                if (music is null) { builder.Label(key.Number, key.Label, CNeutral); return; }
                var playing = string.Equals(_music, music.Id, StringComparison.OrdinalIgnoreCase);
                builder.Action(key.Number, key.Label.Length > 0 ? key.Label : music.Name, playing ? CActive : color,
                    () => ToggleMusicAsync(music.Id), Picture(key.Icon), playing, music.Id,
                    symbol: Symbol(key.Icon), subtitle: music.Subtitle);
                return;
            case KeyKinds.Steps:
                var busy = OnAir(key) || Running(deckId, key) || Sounds(deckId, key) || Scene(deckId, key);
                builder.Action(key.Number, key.Label, busy ? CActive : color, () => StepsAsync(deckId, key),
                    Picture(key.Icon), busy, symbol: Symbol(key.Icon));
                return;
            case KeyKinds.Special:
                SpecialKeyOn(builder, deck, deckId, key);
                return;
            case KeyKinds.Page:
                builder.Action(key.Number, key.Label, color, () => { Go(deckId, key.PageId, Heading(deck, key)); return Task.CompletedTask; },
                    Picture(key.Icon), symbol: Symbol(key.Icon));
                return;
            case KeyKinds.Live:
                builder.Label(key.Number, LiveText(key), color);
                return;
            default:
                return;
        }
    }

    bool Offered(DeckKey key)
    {
        var offers = _payload.Hall.Offers;
        return key.Kind switch
        {
            KeyKinds.Music => offers.Sound,
            KeyKinds.Special => SpecialKeys.ChoosesPlayer(key.Special ?? "")
                ? ((SpecialKeys.PicksPlayer(key.Special ?? "", offers) || SpecialKeys.ShowsWithoutPlayer(key.Special ?? "")) && Shows(key))
                  || key.Sequence.Any(step => Runs(step, offers))
                : SpecialKeys.Offered(key.Special ?? "", offers),
            KeyKinds.Steps => DeckKeys.Offered(key, offers),
            KeyKinds.Live => key.Live switch
            {
                "zeit" or "drittel" or "stand" or "stand.heim" or "stand.gast" => offers.Clock,
                "einblender" => offers.Vmix,
                _ => true,
            },
            _ => true,
        };
    }

    static bool Runs(KeyStep step, HallCapabilities offers) => DeckKeys.Runs(step, offers);

    string LiveText(DeckKey key) => key.Live switch
    {
        "zeit" => _live.Time,
        "drittel" => _live.PeriodLabel.Length > 0 ? _live.PeriodLabel : "Drittel",
        "stand" => $"{_live.HomeScore}:{_live.AwayScore}",
        "stand.heim" => _live.HomeScore,
        "stand.gast" => _live.AwayScore,
        "einblender" => _runner.OnAir.Length > 0 ? _runner.OnAir : key.Label,
        _ => key.Label,
    };

    void SpecialKeyOn(Builder builder, DeckLayout deck, string deckId, DeckKey key)
    {
        var special = key.Special ?? "";
        var color = Rgb(key.Color);
        var label = key.Label.Length > 0 ? key.Label : special;

        if (DefaultStateOf(special) is { } stateId)
        {
            var state = _states.Value(stateId);
            var on = state.Length > 0 && !state.Equals(_states.FirstValue(stateId), StringComparison.OrdinalIgnoreCase);
            builder.Action(key.Number, $"{label}\n{state}", on ? 0xC0201C : 0x1E7B34,
                () => ToggleStateAsync(special, stateId), Picture(key.Icon), forceText: CWhite, symbol: Symbol(key.Icon));
            return;
        }

        if (special is SpecialKeys.GuestLogo)
        {
            var guests = _payload.Game.Side("away");
            if (GuestTeams.EventOf(guests) is not { } playlist)
            {
                builder.Label(key.Number, "Logo Gast\n⚙ Spiel", CNeutral);
                return;
            }
            var name = guests.ShortName.Length > 0 ? guests.ShortName : label;
            builder.Action(key.Number, name, color, () => SpecialAsync(deckId, key, special), Picture(GuestTeams.IconOf(playlist)));
            return;
        }

        if (special is SpecialKeys.Starting6Home or SpecialKeys.Starting6Away)
        {
            var side = SpecialKeys.Side(special);
            if (Own(side) && !_payload.Game.Side(side).HasStarting6)
            {
                builder.Label(key.Number, "Starting 6 fehlt\n⚙ Spiel", CNeutral);
                return;
            }
        }

        if (special is SpecialKeys.SponsorNext)
        {
            var name = key.Label.Length > 0 ? key.Label : "Sponsor";
            if (_runner.SponsorCount < 2)
            {
                builder.Label(key.Number, $"{name}\n–", CNeutral);
                return;
            }
            var next = _runner.SponsorIndex % _runner.SponsorCount + 1;
            builder.Action(key.Number, $"{name}\n{next}/{_runner.SponsorCount}", color, () => SpecialAsync(deckId, key, special),
                Picture(key.Icon), symbol: Symbol(key.Icon));
            return;
        }

        var laeuft = Scene(deckId, key);
        builder.Action(key.Number, label, laeuft ? CActive : color, () => SpecialAsync(deckId, key, special),
            Picture(key.Icon), laeuft, symbol: Symbol(key.Icon));
    }

    static string? DefaultStateOf(string special) => special switch
    {
        SpecialKeys.OverlayToggle => ShowStates.Overlay,
        SpecialKeys.ClockToggle => ShowStates.ClockVisible,
        SpecialKeys.MusicToggle => ShowStates.Music,
        SpecialKeys.AutoBreakMusic => ShowStates.AutoBreakMusic,
        _ => null,
    };

    async Task ToggleStateAsync(string special, string stateId)
    {
        var value = _states.Value(stateId);
        var on = value.Length > 0 && !value.Equals(_states.FirstValue(stateId), StringComparison.OrdinalIgnoreCase);
        switch (special)
        {
            case SpecialKeys.OverlayToggle:
                if (on) await _runner.HideAllAsync(CancellationToken.None);
                else if (_runner.Shown is { Length: > 0 } last) await _runner.ShowTitleAsync(last, KeyContext.None, CancellationToken.None);
                break;
            case SpecialKeys.ClockToggle:
                if (on) await _runner.HideTitleAsync("scoreboard", CancellationToken.None);
                else await _runner.ShowTitleAsync("scoreboard", KeyContext.None, CancellationToken.None);
                break;
            case SpecialKeys.MusicToggle:
                if (on) _runner.StopMusic();
                break;
            case SpecialKeys.AutoBreakMusic:
                _states.Set(ShowStates.AutoBreakMusic, on ? "aus" : "an", "Taste");
                break;
        }
        Bump();
    }

    bool OnAir(DeckKey key)
    {
        if (TitleOf(key) is not { } kind || _runner.Shown.Length == 0) return false;
        if (!_runner.Shown.Equals(kind, StringComparison.OrdinalIgnoreCase)) return false;
        var side = SideOf(key);
        return side.Length == 0 || _runner.ShownSide.Equals(side, StringComparison.OrdinalIgnoreCase);
    }

    static string? TitleOf(DeckKey key) =>
        key.Sequence.FirstOrDefault(step => step.Action == KeyActions.VmixShow) is { Target: { Length: > 0 } target }
            ? target.StartsWith(Keys.KeyRunner.TitlePrefix, StringComparison.OrdinalIgnoreCase)
                ? target[Keys.KeyRunner.TitlePrefix.Length..]
                : target
            : null;

    // Eine Befehlsfolge, die ein Stück anwirft, leuchtet so lange wie eine Musiktaste: was sie
    // spielt, steht in ihrem ersten Musikbefehl.
    bool Sounds(string deckId, DeckKey key) =>
        MusicOf(key) is { } played
        && string.Equals(_music, played, StringComparison.OrdinalIgnoreCase)
        && Started(deckId, key);

    bool Started(string deckId, DeckKey key)
    {
        lock (_gate) return _musicFrom == StepsId(deckId, key);
    }

    static string? MusicOf(DeckKey key) =>
        key.Sequence.FirstOrDefault(step => step.Action == KeyActions.MusicPlay)?.Target is { Length: > 0 } played
            ? played
            : null;

    // Wer eine Taste drückt, die eigene Musik mitbringt, will die alte sofort nicht mehr hören.
    // Sie hört im Moment des Drucks auf und nicht erst, wenn die Folge bei ihrem Musikbefehl
    // ankommt: davor steht manchmal ein Bild, das erst gebaut werden muss, und so lange liefe
    // das alte Stück weiter und seine Taste bliebe gelb.
    void HandOverMusic(DeckKey key)
    {
        if (_music.Length == 0) return;
        if (MusicOf(key) is not { } wanted) return;
        if (string.Equals(_music, wanted, StringComparison.OrdinalIgnoreCase)) return;
        _runner.StopMusic();
    }

    static string StepsId(string deckId, DeckKey key) => $"{deckId}#{key.Number}";

    // Eine Taste, die etwas auf die Wand legt, bleibt markiert, solange es dort steht.
    bool Scene(string deckId, DeckKey key)
    {
        lock (_gate) return _scene.Length > 0 && _scene == StepsId(deckId, key);
    }

    static bool ShowsScene(DeckKey key) =>
        key.Sequence.Any(step => step.Action is KeyActions.LedMedium or KeyActions.LedStart or KeyActions.LedLoop or KeyActions.LedAdverts)
        || (key.Kind == KeyKinds.Special && SpecialKeys.ChoosesPlayer(key.Special ?? ""));

    void NoteScene(string deckId, DeckKey key)
    {
        lock (_gate) _scene = ShowsScene(key) ? StepsId(deckId, key) : "";
    }

    // Noch einmal dieselbe Taste: die Szene ist vorbei. Die Musik blendet aus, die Wand geht
    // auf das Grundbild, und das Deck steht wieder auf seiner Seite.
    async Task CloseSceneAsync(string deckId)
    {
        lock (_gate) _scene = "";
        EndRun();
        _runner.Control("fade");
        Home(deckId);
        await Safe(() => _runner.LedHomeAsync(CancellationToken.None));
        Bump();
    }

    bool Running(string deckId, DeckKey key)
    {
        lock (_gate) return _steps.Contains(StepsId(deckId, key));
    }

    // Ein laufender Ablauf hält seine Taste gelb, bis er fertig ist oder bis die nächste Taste
    // ihn beendet.
    void NoteSteps(string id, bool running)
    {
        lock (_gate)
        {
            if (running) _steps.Add(id);
            else _steps.Remove(id);
        }
        Bump();
    }

    async Task StepsAsync(string deckId, DeckKey key)
    {
        if (Scene(deckId, key))
        {
            await CloseSceneAsync(deckId);
            return;
        }
        if (OnAir(key) && TitleOf(key) is { } live)
        {
            await Safe(() => _runner.HideTitleAsync(live, CancellationToken.None));
            return;
        }
        var ctx = new KeyContext(SideOf(key));
        var id = StepsId(deckId, key);
        var run = NewRun();
        NoteScene(deckId, key);
        HandOverMusic(key);
        if (MusicOf(key) is not null) lock (_gate) _musicFrom = id;
        NoteSteps(id, true);
        async Task RunAsync()
        {
            try { await _runner.RunAsync(key.Sequence, ctx, run.Token); }
            finally
            {
                NoteSteps(id, false);
                lock (_gate) if (_run == run) _run = null;
                run.Dispose();
            }
        }
        if (Detached(key)) _ = Safe(RunAsync);
        else await RunAsync();
        if (key.HomeAfter) Go(deckId, DeckPage.HomeId);
    }

    // Ein Ablauf, der auf etwas wartet, darf den Tastendruck nicht festhalten: das Deck bliebe
    // sonst stehen, bis die Musik oder der Clip fertig ist.
    static bool Detached(DeckKey key) =>
        key.Sequence.Any(step => step.Action is KeyActions.Wait or KeyActions.WaitForMusic or KeyActions.WaitForContent);

    static string SideOf(DeckKey key)
    {
        foreach (var step in key.Sequence)
        {
            var target = step.Target ?? "";
            if (target.EndsWith("_away", StringComparison.OrdinalIgnoreCase) || target.EndsWith("-gast", StringComparison.OrdinalIgnoreCase)) return "away";
            if (target.EndsWith("_home", StringComparison.OrdinalIgnoreCase) || target.EndsWith("-heim", StringComparison.OrdinalIgnoreCase)) return "home";
        }
        return "";
    }

    bool Shows(DeckKey? key)
    {
        var offers = _payload.Hall.Offers;
        return key is null || (key.Livestream && offers.Vmix) || (key.Led && offers.Led);
    }

    bool OnLivestream(Flow flow) => flow.Key?.Livestream ?? true;

    bool OnLed(Flow flow) => (flow.Key?.Led ?? true) && _payload.Hall.Offers.Led;

    // Das Bild ohne Spielerin, das im Moment des Ereignisses faellt.
    Task Moment(DeckKey key, string side, string occasion) =>
        (key.Led) && _payload.Hall.Offers.Led && _runner.Animates
            ? _runner.ShowTeamOnLedAsync(new KeyContext(side, Event: occasion), CancellationToken.None)
            : Task.CompletedTask;

    async Task SpecialAsync(string deckId, DeckKey key, string special)
    {
        if (Scene(deckId, key))
        {
            await CloseSceneAsync(deckId);
            return;
        }
        NoteScene(deckId, key);
        HandOverMusic(key);
        var side = SpecialKeys.Side(special);
        var nobodyToPick = SpecialKeys.ShowsWithoutPlayer(special) && _payload.Game.Side(side).Players.Count == 0;
        if (SpecialKeys.ChoosesPlayer(special) && (nobodyToPick || !(Shows(key) && SpecialKeys.PicksPlayer(special, _payload.Hall.Offers))))
        {
            var ctx = new KeyContext(side, Event: "bestplayer");
            await _runner.RunAsync(key.Sequence, ctx with { Event = "" }, CancellationToken.None);
            if (SpecialKeys.ShowsWithoutPlayer(special) && key.Livestream)
                await Quietly(() => _runner.ShowTitleAsync("bestplayer", ctx, CancellationToken.None));
            Bump();
            return;
        }
        switch (special)
        {
            // Die Taste im Moment des Ereignisses zeigt niemanden: beim Tor den Jubel, bei der
            // Strafe das, was aus ihr folgt. Wer es war, kommt danach mit der Speaker-Taste.
            case SpecialKeys.GoalHome:
            case SpecialKeys.GoalAway:
                await _runner.RunAsync(key.Sequence, new KeyContext(side), CancellationToken.None);
                await Moment(key, side, GoalEvent);
                Open(deckId, new Flow(FlowKind.Players, side, "goal", $"Tor {Team(side)}", key));
                break;
            case SpecialKeys.PenaltyHome:
            case SpecialKeys.PenaltyAway:
                await _runner.RunAsync(key.Sequence, new KeyContext(side), CancellationToken.None);
                await Moment(key, side, "penalty");
                Open(deckId, new Flow(FlowKind.Penalty, side, "penalty", $"Strafe {Team(side)}", key));
                break;
            case SpecialKeys.BestPlayerHome:
            case SpecialKeys.BestPlayerAway:
                await _runner.RunAsync(key.Sequence, new KeyContext(side), CancellationToken.None);
                Open(deckId, new Flow(FlowKind.Players, side, "bestplayer", $"Best Player {Team(side)}", key));
                break;
            case SpecialKeys.GoalSpeakerHome:
            case SpecialKeys.GoalSpeakerAway:
                await _runner.RunAsync(key.Sequence, new KeyContext(side), CancellationToken.None);
                Player? scorer;
                lock (_gate) scorer = _scorers.GetValueOrDefault(side);
                Open(deckId, new Flow(FlowKind.LedPlayers, side, GoalEvent, $"Tor {Team(side)}", key, Scorer: scorer));
                break;
            case SpecialKeys.PenaltySpeakerHome:
            case SpecialKeys.PenaltySpeakerAway:
                await _runner.RunAsync(key.Sequence, new KeyContext(side), CancellationToken.None);
                (Player Player, string Penalty)? penalized;
                lock (_gate) penalized = _penalized.TryGetValue(side, out var last) ? last : null;
                Open(deckId, new Flow(FlowKind.Penalty, side, "penalty", $"Strafe {Team(side)}", key,
                    Penalty: penalized?.Penalty ?? "", Scorer: penalized?.Player));
                break;
            case SpecialKeys.PlayerHome:
            case SpecialKeys.PlayerAway:
                Open(deckId, new Flow(FlowKind.LedMenu, side, "", $"LED {Team(side)}", key));
                break;
            case SpecialKeys.BigSaveHome:
                await _runner.RunAsync(key.Sequence, new KeyContext(side), CancellationToken.None);
                Open(deckId, new Flow(FlowKind.LedPlayers, side, ClipKinds.BigSaveEvent, $"Big Save {Team(side)}", key));
                break;
            case SpecialKeys.SquadIntroHome:
            case SpecialKeys.SquadIntroAway:
                // Die Kadervorstellung ist der Moment der Spielerinnen. Was vorher lief, die
                // Aufwärmmusik etwa, hört hier auf, auch wenn die Taste selbst kein Stück hat.
                _runner.StopMusic();
                await _runner.RunAsync(key.Sequence, new KeyContext(side), CancellationToken.None);
                Open(deckId, new Flow(FlowKind.LedPlayers, side, SquadEvent, $"Kader {Team(side)}", key));
                break;
            case SpecialKeys.Starting6Home:
            case SpecialKeys.Starting6Away:
                // Beide Aufstellungen stehen auf derselben Seite, darum oeffnet sie jede der
                // beiden Tasten. Nur wenn die Gegnerinnen gar keine Sechs gemeldet haben,
                // bleibt es beim Vereinszeichen auf der Wand.
                if (Own(side) || _payload.Game.Side(side).HasStarting6)
                {
                    var sechs = new Flow(FlowKind.Starting6, side, "starting6", "Starting 6", key);
                    Open(deckId, sechs);
                    await SixMusicAsync(deckId, sechs, side);
                }
                else
                {
                    await _runner.RunAsync(key.Sequence, new KeyContext(side), CancellationToken.None);
                    await _runner.ShowGuestLogoOnLedAsync(new KeyContext(side), CancellationToken.None);
                }
                break;
            case SpecialKeys.MusicStop:
                _runner.StopMusic();
                break;
            case SpecialKeys.MusicFade:
                _runner.Control("fade");
                break;
            case SpecialKeys.MusicNext:
                _runner.Control("next");
                break;
            case SpecialKeys.MusicPrevious:
                _runner.Control("previous");
                break;
            case SpecialKeys.MusicPause:
                _runner.Control("pause");
                break;
            case SpecialKeys.GuestLogo:
                await _runner.RunAsync(key.Sequence, new KeyContext(side), CancellationToken.None);
                await _runner.ShowGuestLogoOnLedAsync(new KeyContext(side), CancellationToken.None);
                break;
            case SpecialKeys.Spectators:
                Open(deckId, new Flow(FlowKind.Spectators, "", "", "Zuschauer", key));
                break;
            case SpecialKeys.SponsorNext:
                await _runner.NextSponsorAsync(CancellationToken.None);
                break;
            case SpecialKeys.LedReset:
                // The LED half of PANIC: clear the wall and show the hall's standard picture.
                await Reported("LED", () => _runner.LedBackToGameAsync(CancellationToken.None));
                break;
            case SpecialKeys.VmixReset:
                // The vMix half of PANIC: every overlay channel out except the clock's.
                await Reported("Livestream", () => _runner.HideAllAsync(CancellationToken.None));
                break;
        }
        Bump();
    }

    string Team(string side) =>
        _payload.Game.Side(side).ShortName is { Length: > 0 } name ? name : side == "away" ? "Gast" : "Heim";

    bool Own(string side) => side.Equals(_payload.Game.OwnSide(_payload.Hall.TeamId), StringComparison.OrdinalIgnoreCase);

    void Players(Builder builder, DeckLayout deck, string deckId, Flow flow)
    {
        var team = _payload.Game.Side(flow.Side);
        var extras = new List<(string, Func<Task>)>();
        if (flow.Event == "goal") extras.Add(("Eigentor", () => PickAsync(deckId, flow, null, own: true)));
        else if (team.TopScorerPlayer is { } top) extras.Add(($"{TopScorerLabel}\n{Short(top.Name)}", () => PickAsync(deckId, flow, top)));
        var led = flow.Kind == FlowKind.LedPlayers;
        var prompt = led ? $"{flow.Title}\nauf LED" : flow.Event switch
        {
            "goal" => "Torschützin?",
            "penalty" => $"Strafe {PenaltyLabel(flow.Penalty)}\nwer?",
            _ => flow.Title,
        };
        if (led) extras.Clear();
        var speaker = led && SpecialKeys.IsSpeaker(flow.Key?.Special);
        var assist = speaker && flow.Event == AssistEvent;
        if (assist) extras.Add(("Kein Assist", () => NoAssistAsync(deckId)));
        else if (speaker && flow.Scorer is { } last)
            extras.Insert(0, ($"✓ {last.Display}\n{Short(last.Name)}", () => LedPickAsync(deckId, flow, last)));
        if (speaker && flow.Event == GoalEvent && Own(flow.Side)) extras.Add(("Eigentor", () => OwnGoalLedAsync(deckId, flow)));
        var shown = led && flow.Event is OpeningEvent or SquadEvent ? flow.Scorer : null;
        Picker(builder, deck, deckId, flow, prompt, extras,
            player => led ? LedPickAsync(deckId, flow, player) : PickAsync(deckId, flow, player), taken: assist ? flow.Scorer : null, shown: shown);
    }

    void Picker(Builder builder, DeckLayout deck, string deckId, Flow flow, string prompt,
        IReadOnlyList<(string Label, Func<Task> Press)> extras, Func<Player, Task> pick, int? tint = null, Player? taken = null, Player? shown = null)
    {
        var team = _payload.Game.Side(flow.Side);
        var color = tint ?? (flow.Side == "away" ? CAway : CHome);
        var places = Places(deck).ToList();
        if (places.Count < 2) return;
        var head = places[0];
        var rest = places.Skip(1).ToList();
        var keypad = team.Players.Count + extras.Count > rest.Count && rest.Count >= Keypad.Length + 1 + extras.Count;
        if (!keypad)
        {
            builder.Label(head, prompt, tint ?? CHead);
            var index = 0;
            var starShown = false;
            foreach (var player in team.Players)
            {
                if (index >= rest.Count - extras.Count) break;
                var chosen = player;
                var star = chosen.Number == team.TopScorer;
                starShown |= star;
                var label = star
                    ? $"{TopScorerLabel}\n{Short(chosen.Name)}"
                    : $"{chosen.Display}\n{Short(chosen.Name)}";
                if (chosen.Number == taken?.Number) builder.Label(rest[index++], label, CActive);
                else builder.Action(rest[index++], label, chosen.Number == shown?.Number ? CActive : color, () => pick(chosen));
            }
            foreach (var (label, press) in extras)
            {
                if (starShown && label.StartsWith(TopScorerLabel, StringComparison.Ordinal)) continue;
                if (index < rest.Count) builder.Action(rest[index++], label, color, press);
            }
            return;
        }

        var found = int.TryParse(flow.Entry, out var number) ? team.Find(number) : null;
        if (flow.Entry.Length == 0) builder.Label(head, $"{prompt}\nNummer tippen", tint ?? CHead);
        else if (found is null) builder.Label(head, $"#{flow.Entry}\n?", CNeutral);
        else if (found.Number == taken?.Number) builder.Label(head, $"#{found.Display}\nschoss das Tor", CActive);
        else builder.Action(head, $"#{found.Display} ✓\n{Short(found.Name)}", CActive, () => pick(found));
        for (var i = 0; i < Keypad.Length; i++)
        {
            var digit = Keypad[i];
            builder.Action(rest[i], digit, tint ?? CNeutral, () => TypeAsync(deckId, flow, digit));
        }
        builder.Action(rest[Keypad.Length], "⌫", CNeutral, () => TypeAsync(deckId, flow, null));
        for (var i = 0; i < extras.Count; i++)
            builder.Action(rest[Keypad.Length + 1 + i], extras[i].Label, color, extras[i].Press);
    }

    void Penalty(Builder builder, DeckLayout deck, string deckId, Flow flow)
    {
        var color = flow.Side == "away" ? CAway : CHome;
        var places = Places(deck).ToList();
        var options = new[]
        {
            ("2'", "2", DeckIcons.Strafe2),
            ("2'+2'", "22", DeckIcons.Strafe22),
            ("10'", "10", DeckIcons.Strafe10),
            ("Spieldauer", "match", DeckIcons.Spieldauerstrafe),
        };
        for (var i = 0; i < options.Length && i < places.Count; i++)
        {
            var (label, value, icon) = options[i];
            var led = SpecialKeys.IsSpeaker(flow.Key?.Special);
            builder.Action(places[i], label, led && value == flow.Penalty ? CActive : color, () =>
            {
                Open(deckId, flow with { Kind = led ? FlowKind.LedPlayers : FlowKind.Players, Penalty = value });
                return Task.CompletedTask;
            }, Picture(icon));
        }
    }

    static readonly string[] Keypad = ["1", "2", "3", "4", "5", "6", "7", "8", "9", "0"];

    Task TypeAsync(string deckId, Flow flow, string? digit)
    {
        var entry = digit is null
            ? flow.Entry.Length > 0 ? flow.Entry[..^1] : ""
            : flow.Entry.Length >= 2 ? digit : flow.Entry + digit;
        Open(deckId, flow with { Entry = entry });
        return Task.CompletedTask;
    }

    static string PenaltyLabel(string penalty) => penalty switch
    {
        "2" => "2'",
        "22" => "2'+2'",
        "10" => "10'",
        "match" => "Spieldauer",
        _ => "",
    };

    public const string OpeningEvent = "einlauf";

    public const string SquadEvent = "kader";

    static readonly (string Label, string Event)[] LedOccasions =
    [
        ("Tor", GoalEvent),
        ("Assist", AssistEvent),
        ("Strafe", "penalty"),
        ("Opening", OpeningEvent),
        ("Kader", SquadEvent),
    ];

    const string GoalEvent = "goal";

    const string AssistEvent = "assist";

    void LedMenu(Builder builder, DeckLayout deck, string deckId, Flow flow)
    {
        var places = Places(deck).ToList();
        if (places.Count < 2) return;
        builder.Label(places[0], $"Auf LED zeigen\n{Team(flow.Side)}", CHead);
        var color = flow.Side == "away" ? CAway : CHome;
        for (var i = 0; i < LedOccasions.Length && i + 1 < places.Count; i++)
        {
            var (label, occasion) = LedOccasions[i];
            builder.Action(places[i + 1], label, color,
                () => OpenLedPlayersAsync(deckId, flow, label, occasion));
        }
    }

    Task OpenLedPlayersAsync(string deckId, Flow flow, string label, string occasion)
    {
        Open(deckId, flow with { Kind = FlowKind.LedPlayers, Event = occasion, Title = $"{label} {Team(flow.Side)}", Entry = "" });
        return Task.CompletedTask;
    }

    async Task LedPickAsync(string deckId, Flow flow, Player player)
    {
        var ctx = new KeyContext(flow.Side, player, flow.Penalty, Event: flow.Event);
        if (flow.Event == "penalty" && flow.Penalty.Length > 0)
        {
            _runner.NotePenalty(ctx);
            lock (_gate) _penalized[flow.Side] = (player, flow.Penalty);
        }
        if (flow.Event == AssistEvent) await _runner.ShowAssistOnLedAsync(ctx, CancellationToken.None);
        else await _runner.ShowPlayerOnLedAsync(ctx, CancellationToken.None);
        if (SpecialKeys.IsSpeaker(flow.Key?.Special) && flow.Event == GoalEvent)
            Open(deckId, flow with { Event = AssistEvent, Title = $"Assist {Team(flow.Side)}", Scorer = player, Entry = "" });
        else if (SpecialKeys.IsSpeaker(flow.Key?.Special) || flow.Key?.Special == SpecialKeys.BigSaveHome) Home(deckId);
        // Opening and squad: the choice stays open, so one player after the other can be shown.
        else if (flow.Event is OpeningEvent or SquadEvent) Open(deckId, flow with { Entry = "", Scorer = player });
        else Open(deckId, flow with { Kind = FlowKind.LedMenu, Event = "", Entry = "" });
    }

    // The opponent's own goal: a team animation without a player, then back to the start page.
    async Task OwnGoalLedAsync(string deckId, Flow flow)
    {
        Home(deckId);
        await _runner.ShowTeamOnLedAsync(new KeyContext(flow.Side, Event: ClipKinds.OwnGoalEvent), CancellationToken.None);
    }

    Task NoAssistAsync(string deckId)
    {
        Home(deckId);
        return Task.CompletedTask;
    }

    // Die Starting Six beider Mannschaften auf einer Seite: oben die Gaeste, darunter wir. So
    // sieht der Bediener die ganze Aufstellung und muss zwischen zwei Seiten nicht hin und her.
    void Starting6(Builder builder, DeckLayout deck, string deckId, Flow flow)
    {
        var breite = Math.Max(4, deck.Columns);
        var back = FlowBack(deck);
        Row(builder, deck, deckId, flow, "away", back == 1 ? 2 : 1, breite);
        Row(builder, deck, deckId, flow, "home", breite + 2, breite);

        var weiter = Places(deck).FirstOrDefault(number => number > breite * 2);
        if (weiter > 0)
            builder.Action(weiter, Next(flow) is null ? "✓ Fertig" : "▶▶ Weiter", CBack,
                () => ShowSixAsync(deckId, flow, flow.Side, flow.Position + 1));
    }

    void Row(Builder builder, DeckLayout deck, string deckId, Flow flow, string side, int von, int breite)
    {
        var team = _payload.Game.Side(side);
        var farbe = side == "away" ? CAway : CHome;
        // Welche Mannschaft gerade dran ist, steht an ihrem Namen: zuerst die Gaeste, nach
        // ihrer letzten Spielerin wir.
        builder.Label(von, Team(side), flow.Side.Equals(side, StringComparison.OrdinalIgnoreCase) ? CActive : CHead);
        var plaetze = Places(deck).Where(number => number > von && number < von + breite).ToList();
        var six = team.Starting6Players;
        for (var i = 0; i < six.Count && i < plaetze.Count; i++)
        {
            var player = six[i];
            var position = i + 1;
            var gezeigt = flow.Side.Equals(side, StringComparison.OrdinalIgnoreCase) && flow.Position == position;
            builder.Action(plaetze[i], $"{player.Display}\n{Short(player.Name)}", gezeigt ? CActive : farbe,
                () => ShowSixAsync(deckId, flow, side, position), active: gezeigt);
        }
    }

    // Was «Weiter» als Naechstes zeigt: die naechste Spielerin dieser Seite, nach der letzten
    // der Gaeste die erste von uns, und nach unserer letzten nichts mehr.
    (string Side, int Position)? Next(Flow flow)
    {
        var six = _payload.Game.Side(flow.Side).Starting6Players.Count;
        if (flow.Position < six) return (flow.Side, flow.Position + 1);
        if (flow.Side.Equals("away", StringComparison.OrdinalIgnoreCase)) return ("home", 1);
        return null;
    }

    void Spectators(Builder builder, DeckLayout deck, string deckId)
    {
        var places = Places(deck).ToList();
        var steps = new[] { ("+100", 100), ("+10", 10), ("+1", 1), ("-1", -1), ("-10", -10), ("-100", -100) };
        for (var i = 0; i < steps.Length && i < places.Count - 1; i++)
        {
            var (label, delta) = steps[i];
            builder.Action(places[i], label, CNeutral, () =>
            {
                _payload.SetSpectators(Math.Max(0, _payload.Game.Spectators + delta));
                return Task.CompletedTask;
            });
        }
        if (places.Count > 0)
            builder.Action(places[^1], $"👁 {_payload.Game.Spectators}\nanzeigen", CBack, async () =>
            {
                Home(deckId);
                await Quietly(() => _runner.ShowTitleAsync("spectators", new KeyContext(Text: _payload.Game.Spectators.ToString()), CancellationToken.None));
            });
    }

    async Task PickAsync(string deckId, Flow flow, Player? player, bool own = false)
    {
        var ctx = new KeyContext(flow.Side, player, flow.Penalty, Event: own ? "owngoal" : flow.Event);
        if (flow.Event == "goal") ctx = ctx with { Score = _live.GoalScore(flow.Side, GoalWindow) };
        var kind = flow.Event switch
        {
            "goal" => "player_event",
            "penalty" => "penalty",
            "bestplayer" => "bestplayer",
            _ => "name",
        };
        Home(deckId);
        if (flow.Event == "penalty") _runner.NotePenalty(ctx);
        if (player is not null)
            lock (_gate)
            {
                if (flow.Event == GoalEvent) _scorers[flow.Side] = player;
                if (flow.Event == "penalty") _penalized[flow.Side] = (player, flow.Penalty);
            }
        if (OnLivestream(flow)) await Quietly(() => _runner.ShowTitleAsync(kind, ctx, CancellationToken.None));
        // Die Strafe zeigt die Spielerin erst, wenn der Speaker sie nennt. Die Taste im Moment
        // der Strafe hat schon die Ankuendigung gezeigt; sie hier zu ueberschreiben hiesse, die
        // Halle zweimal dasselbe zu zeigen und die Ankuendigung nie zu Ende zu bringen.
        var zeigt = flow.Event == "bestplayer" || (flow.Event == "penalty" && SpecialKeys.IsSpeaker(flow.Key?.Special));
        if (player is not null && _runner.Animates && OnLed(flow) && zeigt)
            await _runner.ShowPlayerOnLedAsync(ctx, CancellationToken.None);
    }

    async Task ShowSixAsync(string deckId, Flow flow, string side, int position)
    {
        var six = _payload.Game.Side(side).Starting6Players;
        if (position > six.Count)
        {
            // Nach der letzten der Gaeste wechselt die Seite: der Fokus springt zu uns, die
            // Musik der Gaeste blendet aus und unsere beginnt. Erst der naechste Druck zeigt
            // die erste Spielerin.
            if (side.Equals("away", StringComparison.OrdinalIgnoreCase))
            {
                Open(deckId, flow with { Side = "home", Position = 0 });
                await SixMusicAsync(deckId, flow, "home");
                return;
            }
            // Nach unserer letzten ist die Vorstellung zu Ende: Screen und Bande gehen auf das
            // Standardbild zurueck und die Musik blendet aus.
            Home(deckId);
            _runner.Control("fade");
            if (OnLivestream(flow)) await Quietly(() => _runner.HideTitleAsync("starting6", CancellationToken.None));
            if (OnLed(flow)) await Safe(() => _runner.LedBackToGameAsync(CancellationToken.None));
            return;
        }
        var gewechselt = !flow.Side.Equals(side, StringComparison.OrdinalIgnoreCase);
        Open(deckId, flow with { Side = side, Position = position });
        if (gewechselt) await SixMusicAsync(deckId, flow, side);
        var ctx = new KeyContext(side, six[position - 1], Event: position.ToString());
        if (OnLivestream(flow with { Side = side })) await Quietly(() => _runner.ShowTitleAsync("starting6", ctx, CancellationToken.None));
        if (OnLed(flow with { Side = side })) await _runner.ShowPlayerOnLedAsync(ctx, CancellationToken.None);
    }

    // Die Musik der Seite. Gibt es noch zwei Tasten, bringt jede ihr Stueck mit. Gibt es nur
    // noch eine fuer beide Aufstellungen, gehoert ihr erstes Stueck den Gaesten und ihr letztes
    // uns. Die alte blendet aus, damit der Wechsel nicht abgeschnitten klingt.
    async Task SixMusicAsync(string deckId, Flow flow, string side)
    {
        if (SixTrack(deckId, flow, side) is not { Length: > 0 } track) return;
        if (string.Equals(_music, track, StringComparison.OrdinalIgnoreCase)) return;
        _runner.Control("fade");
        _runner.PlayMusic(track);
    }

    string? SixTrack(string deckId, Flow flow, string side)
    {
        var away = side.Equals("away", StringComparison.OrdinalIgnoreCase);
        if (SpecialOf(deckId, away ? SpecialKeys.Starting6Away : SpecialKeys.Starting6Home) is { } eigene
            && Tracks(eigene) is { Count: > 0 } ihre) return ihre[0];
        if (flow.Key is not { } key || Tracks(key) is not { Count: > 0 } beide) return null;
        return away ? beide[0] : beide[^1];
    }

    static IReadOnlyList<string> Tracks(DeckKey key) =>
        key.Sequence.Where(step => step.Action == KeyActions.MusicPlay)
            .Select(step => step.Target ?? "")
            .Where(track => track.Length > 0)
            .ToList();

    DeckKey? SpecialOf(string deckId, string special) =>
        Layout(deckId)?.Pages.SelectMany(page => page.Keys)
            .FirstOrDefault(key => key.Kind == KeyKinds.Special && key.Special == special);

    void Fixed(Builder builder, DeckLayout deck, string deckId, Flow flow)
    {
        var page = CurrentPage(deckId);
        var inFlow = flow.Kind != FlowKind.None;
        var deep = inFlow || (page is not null && !page.IsHome);
        var back = inFlow ? FlowBack(deck) : deck.Back;
        if (deep)
            builder.Action(back, "◀ Zurück", CBack, () => BackAsync(deckId, flow), forceText: CWhite, top: Title(deckId));
        else if (page is null || page.KeyAt(deck.Back).IsEmpty) builder.Empty(deck.Back);
        builder.Action(deck.Panic, "🚨 PANIC", CPanic, () => PanicAsync(CancellationToken.None), forceText: CWhite);
    }

    static int FlowBack(DeckLayout deck) => deck.Panic == 1 ? deck.Back : 1;

    IEnumerable<int> Places(DeckLayout deck)
    {
        var back = FlowBack(deck);
        for (var number = 1; number <= deck.Count; number++)
            if (number != back && number != deck.Panic) yield return number;
    }

    static string Short(string name)
    {
        if (name.Length <= 12) return name;
        var space = name.IndexOf(' ');
        if (space < 1) return name[..12];
        var first = name[..space];
        var family = name[(space + 1)..].TrimStart();
        var shortened = family.Length > 0 ? $"{first} {family[0]}." : first;
        return shortened.Length <= 12 ? shortened : first[..Math.Min(first.Length, 12)];
    }

    void Open(string deckId, Flow flow)
    {
        Set(deckId, flow);
        Bump();
    }

    void Set(string deckId, Flow flow)
    {
        lock (_gate) _flow[deckId] = flow;
    }

    void Go(string deckId, string? pageId, string title = "")
    {
        lock (_gate)
        {
            _flow.Remove(deckId);
            if (pageId is not { Length: > 0 } || pageId == DeckPage.HomeId) _trail.Remove(deckId);
            else
            {
                if (!_trail.TryGetValue(deckId, out var steps)) _trail[deckId] = steps = [];
                steps.Add(new Step(pageId, title));
            }
        }
        Bump();
    }

    void Home(string deckId) => Go(deckId, DeckPage.HomeId);

    // Zurück aus einer Vorstellung nimmt auch das Bild von der Wand. Die letzte Spielerin
    // bleibt stehen, bis jemand sie wegnimmt, und das ist genau diese Taste.
    async Task BackAsync(string deckId, Flow flow)
    {
        var stood = flow.Kind == FlowKind.LedPlayers && flow.Event is OpeningEvent or SquadEvent;
        Back(deckId);
        if (stood) await Safe(() => _runner.LedHomeAsync(CancellationToken.None));
    }

    void Back(string deckId)
    {
        lock (_gate)
        {
            if (_flow.Remove(deckId)) { }
            else if (_trail.TryGetValue(deckId, out var steps) && steps.Count > 0) steps.RemoveAt(steps.Count - 1);
        }
        Bump();
    }

    void Bump()
    {
        TaskCompletionSource<bool> waiting;
        lock (_gate)
        {
            Version++;
            waiting = _changed;
            _changed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        }
        waiting.TrySetResult(true);
    }

    static string? Picture(string? icon) =>
        icon is { Length: > 0 } && DeckIcons.Known(icon) ? icon : null;

    static string Symbol(string? icon) =>
        icon is { Length: > 0 } && !DeckIcons.Known(icon) ? icon : "";

    static int Rgb(string? color)
    {
        if (color is not { Length: 7 } hex || hex[0] != '#') return CNeutral;
        return int.TryParse(hex[1..], System.Globalization.NumberStyles.HexNumber, null, out var value) ? value : CNeutral;
    }

    static string Heading(DeckLayout deck, DeckKey key) =>
        key.Label.Length > 0 ? key.Label : deck.Page(key.PageId)?.Name ?? "";

    sealed record Step(string PageId, string Title);

    enum FlowKind { None, Players, Penalty, Starting6, Spectators, LedMenu, LedPlayers }

    sealed record Flow(FlowKind Kind, string Side, string Event, string Title, DeckKey? Key, string Penalty = "", int Position = 0,
        string Entry = "", Player? Scorer = null, Player? Assist = null, DateTimeOffset Opened = default)
    {
        public static readonly Flow None = new(FlowKind.None, "", "", "", null);
    }

    sealed class Builder(int columns, int rows, bool icons = true)
    {
        readonly Dictionary<int, DeckSlot> _slots = [];

        int Count => columns * rows;

        public void Action(int number, string label, int bg, Func<Task> press, string? icon = null, bool active = false, string? musicId = null, int? forceText = null, string symbol = "", string subtitle = "", string top = "")
        {
            if (number < 1 || number > Count) return;
            var fg = forceText ?? Fg(bg);
            var image = top.Length > 0 ? DeckIcons.Key("", label, fg, top)
                : !icons ? BigText(label, fg)
                : icon is null ? null : DeckIcons.Key(icon, label, fg);
            _slots[number] = new DeckSlot(number, label, image, bg, fg, true, press, active, musicId, icons ? symbol : "", subtitle, top);
        }

        public void Label(int number, string label, int bg)
        {
            if (number < 1 || number > Count) return;
            var fg = Fg(bg);
            _slots[number] = new DeckSlot(number, label, icons ? null : BigText(label, fg), bg, fg, false, null);
        }

        static string? BigText(string label, int fg) => label.Length > 0 ? DeckIcons.TextKey(label, fg) : null;

        public void Empty(int number)
        {
            if (number < 1 || number > Count) return;
            _slots[number] = new DeckSlot(number, "", null, CEmpty, CWhite, false, null);
        }

        public void Fill(int color)
        {
            for (var n = 1; n <= Count; n++)
                if (!_slots.ContainsKey(n)) _slots[n] = new DeckSlot(n, "", null, color, Fg(color), false, null);
        }

        public IReadOnlyList<DeckSlot> ToSlots() =>
            Enumerable.Range(1, Count).Select(n => _slots.TryGetValue(n, out var slot) ? slot : new DeckSlot(n, "", null, CEmpty, CWhite, false, null)).ToList();

        static int Fg(int bg)
        {
            var r = (bg >> 16) & 0xFF;
            var g = (bg >> 8) & 0xFF;
            var b = bg & 0xFF;
            return r * 299 + g * 587 + b * 114 > 140000 ? CHead : CWhite;
        }
    }
}
