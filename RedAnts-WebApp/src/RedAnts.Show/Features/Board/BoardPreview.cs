using RedAnts.Show.Domain;

namespace RedAnts.Show.Features.Board;

public sealed record PreviewTitle(string Kind, string Side, string Name, string Number = "", string Event = "", string Info = "");

public sealed record PreviewTeams(string Home, string Away, string HomeShort, string AwayShort)
{
    public static readonly PreviewTeams Sample = new("Red Ants", "Gegner", "RAW", "GEG");

    public string Of(string side) => side == "away" ? Away : Home;

    public string ShortOf(string side) => side == "away" ? AwayShort : HomeShort;

    public static string OwnSide(Game game) => Own(game.Away) && !Own(game.Home) ? "away" : "home";

    public static GameTeam Team(Game game, string side) =>
        game.Side((side == "away") == (OwnSide(game) == "home") ? "away" : "home");

    public static PreviewTeams From(Game game)
    {
        var own = Team(game, "home");
        var other = Team(game, "away");
        return new(Name(own, Sample.Home), Name(other, Sample.Away), Short(own, Sample.HomeShort), Short(other, Sample.AwayShort));
    }

    static bool Own(GameTeam team) =>
        team.LongName.Contains("Red Ants", StringComparison.OrdinalIgnoreCase) || team.LongName.Contains("Rychenberg", StringComparison.OrdinalIgnoreCase);

    static string Name(GameTeam team, string fallback) => team.LongName is { Length: > 0 } name ? name : fallback;

    static string Short(GameTeam team, string fallback) =>
        team.ShortName is { Length: > 0 } name ? name : team.LongName.Length > 0 ? GameTeam.ShortNameOf(team.LongName) : fallback;
}

public sealed record PreviewPick(string Purpose, string Side, bool Live, bool OnLed, Player? Suggested = null, string Penalty = "", bool LengthChosen = false)
{
    public const string ScorerLive = "scorer-live";
    public const string ScorerLed = "scorer-led";
    public const string AssistLed = "assist-led";
    public const string PenaltyLive = "penalty-live";
    public const string PenaltyLed = "penalty-led";
    public const string Best = "best";
    public const string Starting6 = "starting6";
    public const string PlayerLed = "player-led";

    public bool Many => Purpose == Starting6;

    public bool AsksPenalty => Purpose is PenaltyLive or PenaltyLed;

    public bool ChoosesLength => AsksPenalty && !LengthChosen;

    public string? Without => Purpose switch
    {
        ScorerLive or ScorerLed => BoardPreview.OwnGoal,
        AssistLed => "Kein Assist",
        _ => null,
    };

    public string Prompt(PreviewTeams teams) => Purpose switch
    {
        ScorerLive => $"Tor {teams.Of(Side)}: Torschützin für den Livestream?",
        ScorerLed => $"Tor {teams.Of(Side)}: Torschützin für die LED-Wand?",
        AssistLed => $"Assist {teams.Of(Side)} für die LED-Wand?",
        PenaltyLive => $"Strafe {teams.Of(Side)}: Dauer und Spielerin für den Livestream",
        PenaltyLed => $"Strafe {teams.Of(Side)}: Spielerin für die LED-Wand",
        Best => $"Best Player {teams.Of(Side)}?",
        Starting6 => $"Starting Six {teams.Of(Side)}: der Reihe nach antippen",
        _ => $"Spielerin {teams.Of(Side)} auf die LED-Wand?",
    };
}

public sealed record LedClip(string Kind, string Penalty, string Side, Player Player)
{
    public const string Goal = "tor";
    public const string Assist = "assist";
    public const string GoalAgainst = "gegentor";
    public const string PenaltyHome = "strafe-heim";
    public const string PenaltyAway = "strafe-gast";
    public const string SixHome = "six-heim";
    public const string SixAway = "six-gast";
    public const string BestHome = "bp-heim";
    public const string BestAway = "bp-gast";

    public static string PenaltyOf(string length) => length switch
    {
        "2'+2'" => "22",
        "10'" => "10",
        "Spieldauer" => "match",
        _ => "2",
    };
}

public sealed record PreviewMemory(Player? Scorer = null, Player? Penalized = null, string Penalty = "");

public sealed record BoardPreview(
    PreviewTitle? Title = null,
    bool Scoreboard = true,
    string? Led = null,
    string LedText = "",
    int Home = 0,
    int Away = 0,
    PreviewTeams? Names = null,
    PreviewMemory? HomeMemory = null,
    PreviewMemory? AwayMemory = null,
    LedClip? Clip = null)
{
    public const string OwnGoal = "Eigentor";

    public static readonly BoardPreview Start = new();

    public static readonly IReadOnlyList<string> Penalties = ["2'", "2'+2'", "10'", "Spieldauer"];

    public PreviewTeams Teams => Names ?? PreviewTeams.Sample;

    public PreviewMemory MemoryOf(string side) => (side == "away" ? AwayMemory : HomeMemory) ?? new PreviewMemory();

    BoardPreview Remember(string side, PreviewMemory memory) =>
        side == "away" ? this with { AwayMemory = memory } : this with { HomeMemory = memory };

    public static Player SamplePlayer(string side) =>
        side == "away" ? new Player(9, "Spielerin Gegner") : new Player(17, "Spielerin Red Ants");

    public static string SideOf(ButtonAction action) =>
        action.Special is { } special && special.EndsWith("-gast", StringComparison.Ordinal) ? "away" : "home";

    public (BoardPreview Preview, PreviewPick? Pick) Press(ButtonAction action, BoardFunctions functions)
    {
        var next = Run(Phases(action)[0].Steps, functions);
        if (action.Kind != KeyKinds.Special || action.Special is not { } special) return (next, null);
        var side = SideOf(action);
        var live = functions.Livestream && action.Livestream;
        var led = functions.Led && action.Led;
        var memory = next.MemoryOf(side);
        PreviewPick? Ask(string purpose, bool shows, Player? suggested = null, string penalty = "") =>
            functions.Players && shows ? new PreviewPick(purpose, side, live, led, suggested, penalty) : null;
        switch (special)
        {
            case SpecialKey.GoalHome or SpecialKey.GoalAway:
                var scored = side == "away" ? next with { Away = next.Away + 1 } : next with { Home = next.Home + 1 };
                return (scored, Ask(PreviewPick.ScorerLive, live));
            case SpecialKey.GoalSpeakerHome or SpecialKey.GoalSpeakerAway:
                return (next, Ask(PreviewPick.ScorerLed, led, memory.Scorer));
            case SpecialKey.PenaltyHome or SpecialKey.PenaltyAway:
                return (next, Ask(PreviewPick.PenaltyLive, live, penalty: Penalties[0]));
            case SpecialKey.PenaltySpeakerHome or SpecialKey.PenaltySpeakerAway:
                return (next, Ask(PreviewPick.PenaltyLed, led, memory.Penalized, memory.Penalty.Length > 0 ? memory.Penalty : Penalties[0]));
            case SpecialKey.BestPlayerHome or SpecialKey.BestPlayerAway:
                return (next, Ask(PreviewPick.Best, live || led));
            case SpecialKey.PlayerHome or SpecialKey.PlayerAway:
                return (next, Ask(PreviewPick.PlayerLed, led));
            case SpecialKey.Starting6Home or SpecialKey.Starting6Away:
                var opened = led && side == "away" ? next.WithLed("gast", next.Teams.Away) : next;
                return (opened, Ask(PreviewPick.Starting6, live || led));
            default:
                return (next.Special(special, functions), null);
        }
    }

    public BoardPreview Run(IEnumerable<KeyStep> steps, BoardFunctions functions) =>
        steps.Aggregate(this, (preview, step) => preview.Step(step, functions));

    public static IReadOnlyList<(int Ms, IReadOnlyList<KeyStep> Steps)> Phases(ButtonAction action)
    {
        var phases = new List<(int, IReadOnlyList<KeyStep>)>();
        var wait = 0;
        var current = new List<KeyStep>();
        foreach (var step in action.Sequence)
        {
            if (step.Action != KeyActions.Wait)
            {
                current.Add(step);
                continue;
            }
            phases.Add((wait, current));
            wait = Math.Clamp(step.Ms ?? 0, 0, 120000);
            current = [];
        }
        phases.Add((wait, current));
        return phases;
    }

    public (BoardPreview Preview, PreviewPick? Next) Choose(PreviewPick pick, Player? player)
    {
        var side = pick.Side;
        var team = Teams.Of(side);
        var number = player is { Number: > 0 } ? player.Number.ToString() : "";
        var name = player?.Name ?? pick.Without ?? "";
        var shown = $"{number}|{name}";
        var own = side == "home";
        var memory = MemoryOf(side);
        LedClip? ClipOf(string home, string away, string penalty = "") =>
            player is null ? null : new LedClip(own ? home : away, penalty, side, player);
        switch (pick.Purpose)
        {
            case PreviewPick.ScorerLive:
                var goal = pick.Live ? this with { Title = new PreviewTitle("player_event", side, name, number, "TOR", team) } : this;
                return (goal.Remember(side, memory with { Scorer = player }), null);
            case PreviewPick.ScorerLed:
                var onLed = pick.OnLed ? WithLed(own ? "tor" : "tor-gast", shown, ClipOf(LedClip.Goal, LedClip.GoalAgainst)) : this;
                var remembered = onLed.Remember(side, memory with { Scorer = player });
                return (remembered, player is null ? null : pick with { Purpose = PreviewPick.AssistLed, Suggested = null });
            case PreviewPick.AssistLed:
                return (player is null || !pick.OnLed || !own ? this : WithLed("assist", shown, ClipOf(LedClip.Assist, LedClip.Assist)), null);
            case PreviewPick.PenaltyLive:
                var penalty = pick.Live ? this with { Title = new PreviewTitle("penalty", side, name, number, pick.Penalty, $"Strafe · {team}") } : this;
                if (pick.OnLed && player is not null) penalty = penalty.WithLed("strafe", $"{shown}|{pick.Penalty}", ClipOf(LedClip.PenaltyHome, LedClip.PenaltyAway, LedClip.PenaltyOf(pick.Penalty)));
                return (penalty.Remember(side, memory with { Penalized = player, Penalty = pick.Penalty }), null);
            case PreviewPick.PenaltyLed:
                var punished = pick.OnLed ? WithLed("strafe", $"{shown}|{pick.Penalty}", ClipOf(LedClip.PenaltyHome, LedClip.PenaltyAway, LedClip.PenaltyOf(pick.Penalty))) : this;
                return (punished.Remember(side, memory with { Penalized = player, Penalty = pick.Penalty }), null);
            case PreviewPick.Best:
                var best = pick.Live ? this with { Title = new PreviewTitle("bestplayer", side, name, number, "MVP", $"Best Player · {team}") } : this;
                return (pick.OnLed && player is not null ? best.WithLed("spielerin", shown, ClipOf(LedClip.BestHome, LedClip.BestAway)) : best, null);
            case PreviewPick.Starting6:
                var six = pick.Live ? this with { Title = new PreviewTitle("starting6", side, name, number, "", $"Starting Six · {team}") } : this;
                return (pick.OnLed && player is not null ? six.WithLed("einlauf", shown, ClipOf(LedClip.SixHome, LedClip.SixAway)) : six, pick);
            default:
                return (pick.OnLed ? WithLed("spielerin", shown) : this, null);
        }
    }

    public BoardPreview Finish(PreviewPick pick) =>
        pick.Purpose == PreviewPick.Starting6 && Title?.Kind == "starting6" ? this with { Title = null } : this;

    BoardPreview Step(KeyStep step, BoardFunctions functions)
    {
        switch (step.Action)
        {
            case KeyActions.VmixShow when functions.Livestream:
                var kind = KindOf(step.Target);
                if (IsScoreboard(kind)) return this with { Scoreboard = true };
                var side = step.Side is { Length: > 0 } given ? given : SideOfTarget(step.Target);
                return this with { Title = TitleOf(kind, side, step.Text) };
            case KeyActions.VmixText when functions.Livestream:
                return this with { Title = new PreviewTitle("message", "", step.Text is { Length: > 0 } text ? text : "Meldung") };
            case KeyActions.VmixHide when functions.Livestream:
                var hidden = KindOf(step.Target);
                if (hidden is "" or "*") return this with { Title = null };
                if (IsScoreboard(hidden)) return this with { Scoreboard = false };
                return Title?.Kind == hidden ? this with { Title = null } : this;
            case KeyActions.LedStart when functions.Led:
                var name = LedName(step.Target);
                return name is "" or "stopp" ? this with { Led = null, LedText = "", Clip = null } : WithLed(name, "");
            case KeyActions.LedStop when functions.Led:
                return this with { Led = null, LedText = "", Clip = null };
            default:
                return this;
        }
    }

    BoardPreview Special(string special, BoardFunctions functions) => special switch
    {
        SpecialKey.GuestLogo when functions.Led => WithLed("gast", Teams.Away),
        SpecialKey.OverlayToggle when functions.Livestream => this with { Title = null },
        SpecialKey.ClockToggle when functions.Livestream => this with { Scoreboard = !Scoreboard },
        SpecialKey.LedReset when functions.Led => this with { Led = null, LedText = "" },
        SpecialKey.VmixReset when functions.Livestream => this with { Title = null },
        _ => this,
    };

    BoardPreview WithLed(string name, string text, LedClip? clip = null) => this with { Led = name, LedText = text, Clip = clip };

    public PreviewTitle TitleOf(string kind, string side, string text = "")
    {
        var team = side.Length > 0 ? Teams.Of(side) : "";
        var player = SamplePlayer(side);
        var number = player.Number.ToString();
        return kind switch
        {
            "player_event" => new PreviewTitle(kind, side, player.Name, number, "TOR", team),
            "penalty" => new PreviewTitle(kind, side, player.Name, number, "2'", $"Strafe · {team}"),
            "bestplayer" => new PreviewTitle(kind, side, player.Name, number, "MVP", $"Best Player · {team}"),
            "name" or "starting6" => new PreviewTitle(kind, side, player.Name, number, "", team),
            "timeout" => new PreviewTitle(kind, side, "Timeout", Info: team),
            "coach" => new PreviewTitle(kind, side, "Coach", Info: team),
            "referee" => new PreviewTitle(kind, side, "Schiedsrichter", Info: "Schiedsrichterpaar"),
            "commentary" => new PreviewTitle(kind, side, "Kommentar", Info: text),
            "result" => new PreviewTitle(kind, side, $"{Teams.Home} – {Teams.Away}", Info: "Resultat"),
            "opener" => new PreviewTitle(kind, side, $"{Teams.Home} – {Teams.Away}", Info: "Heute live"),
            "lineup_home" => new PreviewTitle(kind, "home", Teams.Home, Info: "Aufstellung"),
            "lineup_away" => new PreviewTitle(kind, "away", Teams.Away, Info: "Aufstellung"),
            _ => new PreviewTitle(kind, side, text is { Length: > 0 } ? text : kind),
        };
    }

    public static string TemplateOf(PreviewTitle title) => title.Kind switch
    {
        "player_event" or "penalty" or "bestplayer" => "number2",
        "name" or "starting6" => "number1",
        "result" or "opener" => "card",
        "lineup_home" or "lineup_away" => "lineup",
        _ => title.Info.Length > 0 ? "lines2" : "lines1",
    };

    static bool IsScoreboard(string kind) => kind.Equals("scoreboard", StringComparison.OrdinalIgnoreCase);

    static string KindOf(string? target) =>
        target is { Length: > 0 } text && text.StartsWith("title:", StringComparison.OrdinalIgnoreCase) ? text[6..] : target ?? "";

    static string LedName(string? target) =>
        target is { Length: > 0 } text && text.StartsWith("led:", StringComparison.OrdinalIgnoreCase) ? text[4..] : target ?? "";

    static string SideOfTarget(string? target)
    {
        var text = target ?? "";
        if (text.EndsWith("_away", StringComparison.OrdinalIgnoreCase) || text.EndsWith("-gast", StringComparison.OrdinalIgnoreCase)) return "away";
        if (text.EndsWith("_home", StringComparison.OrdinalIgnoreCase) || text.EndsWith("-heim", StringComparison.OrdinalIgnoreCase)) return "home";
        return "";
    }
}
