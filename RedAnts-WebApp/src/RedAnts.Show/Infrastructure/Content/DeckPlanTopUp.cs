using RedAnts.Show.Domain;
using RedAnts.Show.Features.Music;

namespace RedAnts.Show.Infrastructure.Content;

// Die Belegung des Streamdeck XL für einen Spieltag: welche Taste was auslöst und was dabei auf
// Screen und Bande läuft. Sie wird einmal geschrieben und ist danach Konfiguration wie jede
// andere, im Backoffice unter «Buttons» und «Belegung» zu ändern.
//
// Keine Zeitangaben, wo sich eine Dauer aus der Sache ergibt: «warten.musik» wartet auf das Ende
// des Stücks, «warten.inhalt» auf das Ende des Films. Nur das Standbild der Abfolge braucht eine
// Zahl, weil ein Bild von sich aus nicht aufhört.
public static class DeckPlanTopUp
{
    public const string SettingKey = "Show:TabBoard:DeckPlan";
    public const string Version = "1-spieltag";

    public const int PictureMs = 20000;

    public static class Buttons
    {
        public const string Warmup = TabBoardPhases.Warmup;
        public const string Gastro = TabBoardPhases.Gastro;
        public const string Raffle = TabBoardPhases.Raffle;
        public const string Sponsors = "sponsorenvideo";
        public const string Mobiliar = "mobiliar-unihockey";
        public const string LidlWelcome = TabBoardPhases.LidlWelcome;
        public const string Entrance = "einlaufmusik";
        public const string Adverts = "werbeschlaufe";
        public const string BreakWithRaffle = "pause-mit-gewinnspiel";
        public const string BreakWithout = "pause-ohne-gewinnspiel";
        public const string BreakMusic = TabBoardPhases.BreakMusic;
        public const string BreakTwoFirst = "zweite-pause-teil-1";
        public const string BreakTwoSecond = "zweite-pause-teil-2";
        public const string RaffleMusic = "musik-waehrend-gewinnspiel";
        public const string LidlEnd = TabBoardPhases.LidlEnd;
        public const string Win = TabBoardPhases.AfterMusic;
        public const string Loss = "nach-dem-spiel-niederlage-red-ants";
    }

    public static class Media
    {
        public const string Fp = "FP Screen";
        public const string Ochsner = "Ochsner";
        public const string Kempa = "Kempa";
        public const string Update = "Update";
        public const string Elpag = "ELPAG";
        public const string Mobiliar = "Mobiliar";
        public const string Lidl = "LIDL";
        public const string LidlStart = "LIDL Anfang";
        public const string Raffle = "Gewinnspiel";
        public const string Timeout = "Timeout Screen";

        public static readonly IReadOnlyList<string> All =
            [Fp, Ochsner, Kempa, Update, Elpag, Mobiliar, Lidl, LidlStart, Raffle, Timeout];

        public static readonly IReadOnlyList<string> Loop = [Fp, Ochsner, Kempa, Update, Elpag];

        public static readonly IReadOnlyList<string> BeforeGame = [Fp, Ochsner, Kempa, Update];
    }

    public const string GastroClip = "gastro";
    public const string NoiseClip = "noise";

    public const string RaffleMusicName = "Gewinnspiel";
    public const string BestPlayerMusicName = "Best Player";

    // Fehlt ein Medium, wird nichts geschrieben: eine halbe Belegung wäre schlimmer als die alte.
    public static TabBoard? Fill(TabBoard board, LedMediaLibrary media, IReadOnlyList<MusicItem> music)
    {
        var plan = new DeckPlan(board, media, music);
        return plan.Complete ? plan.Build() : null;
    }

    public static IReadOnlyList<string> MissingMedia(LedMediaLibrary media) =>
        Media.All.Where(name => Named(media, name) is null).ToList();

    public static LedMedium? Named(LedMediaLibrary media, string name) =>
        media.Items.FirstOrDefault(m => m.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    public static MusicItem? Track(IReadOnlyList<MusicItem> music, string name) =>
        music.FirstOrDefault(item => item.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
        ?? music.FirstOrDefault(item => item.Display.Contains(name, StringComparison.OrdinalIgnoreCase));
}

internal sealed class DeckPlan
{
    readonly LedMediaLibrary _media;
    readonly IReadOnlyList<MusicItem> _music;
    readonly List<BoardButton> _buttons;
    readonly TabBoard _board;

    public DeckPlan(TabBoard board, LedMediaLibrary media, IReadOnlyList<MusicItem> music)
    {
        _board = board;
        _media = media;
        _music = music;
        _buttons = board.Buttons.ToList();
    }

    public bool Complete => DeckPlanTopUp.MissingMedia(_media).Count == 0;

    public TabBoard Build()
    {
        BeforeGame();
        DuringGame();
        Breaks();
        AfterGame();
        var arranged = _board with { Buttons = _buttons };
        return arranged with { Layouts = DeckPlanLayout.Of(arranged) };
    }

    string Medium(string name) => DeckPlanTopUp.Named(_media, name)!.Id;

    KeyStep Show(string name) => new(KeyActions.LedMedium, KeyActions.MediumPrefix + Medium(name));

    static KeyStep Animation(string clip) => new(KeyActions.LedMedium, KeyActions.ClipPrefix + clip);

    static KeyStep Home => new(KeyActions.LedStop);

    static KeyStep UntilMusicEnds => new(KeyActions.WaitForMusic);

    static KeyStep UntilContentEnds => new(KeyActions.WaitForContent);

    KeyStep Loop(IReadOnlyList<string> names) =>
        new(KeyActions.LedLoop, KeyActions.LoopTarget(names.Select(Medium)), DeckPlanTopUp.PictureMs);

    KeyStep? Play(string buttonId) =>
        Music(buttonId) is { } id ? new KeyStep(KeyActions.MusicPlay, id) : null;

    KeyStep? PlayTrack(string name) =>
        DeckPlanTopUp.Track(_music, name) is { } track ? new KeyStep(KeyActions.MusicPlay, track.Id) : null;

    string? Music(string buttonId) =>
        Find(buttonId) is { } button
            ? button.Action.MusicId ?? button.Action.Sequence.FirstOrDefault(s => s.Action == KeyActions.MusicPlay)?.Target
            : null;

    static KeyStep[] Steps(params KeyStep?[] steps) => steps.OfType<KeyStep>().ToArray();

    BoardButton? Find(string id) =>
        _buttons.FirstOrDefault(b => b.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    BoardButton? FindSpecial(string special) =>
        _buttons.FirstOrDefault(b => b.Action.Kind == KeyKinds.Special && b.Action.Special == special);

    void Rework(BoardButton? button, Func<BoardButton, BoardButton> change)
    {
        if (button is null) return;
        var index = _buttons.FindIndex(b => b.Id == button.Id);
        if (index >= 0) _buttons[index] = change(_buttons[index]);
    }

    // Eine Taste, die Musik und Bild zugleich auslöst, ist eine Befehlsfolge. Die Musik bleibt
    // dieselbe, auch die der anderen Ligen: nur das Bild kommt dazu.
    void Sequence(string id, string label, string color, params KeyStep?[] steps)
    {
        var filled = Steps(steps);
        Rework(Find(id), b => b with
        {
            Label = label,
            Color = color,
            Action = new ButtonAction(KeyKinds.Steps, Steps: filled, Livestream: b.Action.Livestream, Led: b.Action.Led),
            PerLeague = b.PerLeague?.ToDictionary(
                v => v.Key,
                v => new ButtonAction(KeyKinds.Steps, Steps: WithMusicOf(v.Value, filled), Livestream: v.Value.Livestream, Led: v.Value.Led),
                StringComparer.OrdinalIgnoreCase),
        });
    }

    static KeyStep[] WithMusicOf(ButtonAction variant, IReadOnlyList<KeyStep> steps)
    {
        var id = variant.MusicId ?? variant.Sequence.FirstOrDefault(s => s.Action == KeyActions.MusicPlay)?.Target;
        return id is null
            ? [.. steps]
            : [.. steps.Select(step => step.Action == KeyActions.MusicPlay ? step with { Target = id } : step)];
    }

    void Named(string id, string label, string? color = null) =>
        Rework(Find(id), b => b with { Label = label, Color = color ?? b.Color });

    void Special(string special, string label, string color, params KeyStep?[] steps)
    {
        var filled = Steps(steps);
        Rework(FindSpecial(special), b => b with
        {
            Label = label,
            Color = color,
            Action = b.Action with { Steps = filled.Length > 0 ? filled : b.Action.Steps },
        });
    }

    void Add(string id, string label, string color, string category, IReadOnlyList<string>? leagues, params KeyStep?[] steps)
    {
        if (Find(id) is not null) return;
        _buttons.Add(new BoardButton(id, label, color,
            new ButtonAction(KeyKinds.Steps, Steps: Steps(steps)), Category: category, Leagues: leagues));
    }

    void BeforeGame()
    {
        Named(DeckPlanTopUp.Buttons.Warmup, "Aufwärmen");
        Sequence(DeckPlanTopUp.Buttons.Gastro, "Gastro (Win4)", TabBoardPhases.Open,
            Animation(DeckPlanTopUp.GastroClip), Play(DeckPlanTopUp.Buttons.Gastro), UntilMusicEnds, Home);
        Sequence(DeckPlanTopUp.Buttons.Raffle, "Gewinnspiel Werbung", TabBoardPhases.Open,
            Show(DeckPlanTopUp.Media.Raffle), PlayTrack(DeckPlanTopUp.RaffleMusicName), UntilContentEnds, Home);
        Add(DeckPlanTopUp.Buttons.Sponsors, "Sponsorenvideo", TabBoardPhases.Open,
            TabBoardStart.Categories.Before, null,
            Play(DeckPlanTopUp.Buttons.BreakMusic), Loop(DeckPlanTopUp.Media.BeforeGame));
        Special(SpecialKey.SquadIntroAway, "Kadervorstellung Gast", TabBoardPhases.Away);
        Special(SpecialKey.SquadIntroHome, "Kadervorstellung Red Ants", TabBoardPhases.Home);

        Sequence(DeckPlanTopUp.Buttons.Mobiliar, "Mobiliar Unihockey", TabBoardPhases.Open,
            Play(DeckPlanTopUp.Buttons.Mobiliar), Show(DeckPlanTopUp.Media.Mobiliar), UntilContentEnds, Home);
        Sequence(DeckPlanTopUp.Buttons.LidlWelcome, "LIDL Welcome", TabBoardPhases.Open,
            Play(DeckPlanTopUp.Buttons.LidlWelcome), Show(DeckPlanTopUp.Media.LidlStart), UntilContentEnds, Home);
        Sequence(DeckPlanTopUp.Buttons.Entrance, "Einlaufmusik", TabBoardPhases.Open,
            Animation(DeckPlanTopUp.NoiseClip), Play(DeckPlanTopUp.Buttons.Entrance));
    }

    void DuringGame()
    {
        foreach (var home in new[] { true, false })
        {
            var color = home ? TabBoardPhases.Home : TabBoardPhases.Away;
            var side = home ? "home" : "away";
            Special(home ? SpecialKey.GoalHome : SpecialKey.GoalAway, home ? "Tor RA" : "Tor Gast", color,
                Play(TabBoardPhases.GoalNow(home)));
            Special(home ? SpecialKey.PenaltyHome : SpecialKey.PenaltyAway, home ? "Strafe RA" : "Strafe Gast", color,
                Play(TabBoardPhases.PenaltyNow(home)));
            Special(home ? SpecialKey.GoalSpeakerHome : SpecialKey.GoalSpeakerAway, "Tor Speaker", color);
            Special(home ? SpecialKey.PenaltySpeakerHome : SpecialKey.PenaltySpeakerAway, "Strafe Speaker", color);
            Sequence(TabBoardPhases.Timeout(home), "Timeout", color,
                Play(TabBoardPhases.Timeout(home)),
                new KeyStep(KeyActions.VmixShow, "title:timeout", Event: "timeout", Side: side),
                Show(DeckPlanTopUp.Media.Timeout));
            Sequence(TabBoardPhases.EmptyNet(home), "Empty Net", color,
                new KeyStep(KeyActions.VmixShow, "title:emptynet", Event: "emptynet", Side: side));
        }
        Special(SpecialKey.BigSaveHome, "Big Save", TabBoardPhases.Home);
        Add(DeckPlanTopUp.Buttons.Adverts, "Werbeschlaufe", TabBoardPhases.Open,
            TabBoardStart.Categories.Led, null, new KeyStep(KeyActions.LedAdverts));
    }

    // Der Ablauf einer Pause: Durchsage, Gastro, wahlweise das Gewinnspiel, danach die Schlaufe
    // der Sponsoren, die bis zum Abbruch läuft.
    KeyStep?[] BreakRun(bool raffle) =>
    [
        Play(TabBoardPhases.LidlBreak), Show(DeckPlanTopUp.Media.Lidl), UntilMusicEnds,
        Animation(DeckPlanTopUp.GastroClip), Play(DeckPlanTopUp.Buttons.Gastro), UntilMusicEnds,
        raffle ? Show(DeckPlanTopUp.Media.Raffle) : null,
        raffle ? PlayTrack(DeckPlanTopUp.RaffleMusicName) : null,
        raffle ? UntilContentEnds : null,
        Play(DeckPlanTopUp.Buttons.BreakMusic), Loop(DeckPlanTopUp.Media.Loop),
    ];

    void Breaks()
    {
        Add(DeckPlanTopUp.Buttons.BreakWithRaffle, "1. Pause (mit Gewinnspiel)", TabBoardPhases.Open,
            TabBoardStart.Categories.Break, [TabBoardStart.Lupl], BreakRun(raffle: true));
        Add(DeckPlanTopUp.Buttons.BreakWithout, "Pause (ohne Gewinnspiel)", TabBoardPhases.Open,
            TabBoardStart.Categories.Break, null, BreakRun(raffle: false));
        Named(DeckPlanTopUp.Buttons.BreakMusic, "Musik während Pause");
        Add(DeckPlanTopUp.Buttons.BreakTwoFirst, "2. Pause (1. Teil)", TabBoardPhases.Open,
            TabBoardStart.Categories.Break, null,
            Play(TabBoardPhases.LidlBreak), Show(DeckPlanTopUp.Media.Lidl), UntilMusicEnds,
            Animation(DeckPlanTopUp.GastroClip), Play(DeckPlanTopUp.Buttons.Gastro), UntilMusicEnds, Home);
        Add(DeckPlanTopUp.Buttons.RaffleMusic, "Musik während Gewinnspiel", TabBoardPhases.Open,
            TabBoardStart.Categories.Break, null,
            Home, PlayTrack(DeckPlanTopUp.RaffleMusicName));
        Add(DeckPlanTopUp.Buttons.BreakTwoSecond, "2. Pause (2. Teil)", TabBoardPhases.Open,
            TabBoardStart.Categories.Break, null,
            Play(DeckPlanTopUp.Buttons.BreakMusic), Loop(DeckPlanTopUp.Media.Loop));
    }

    void AfterGame()
    {
        Special(SpecialKey.BestPlayerAway, "Best Player", TabBoardPhases.Away, PlayTrack(DeckPlanTopUp.BestPlayerMusicName));
        Special(SpecialKey.BestPlayerHome, "Best Player", TabBoardPhases.Home, PlayTrack(DeckPlanTopUp.BestPlayerMusicName));
        Sequence(DeckPlanTopUp.Buttons.LidlEnd, "LIDL Ende", TabBoardPhases.Open,
            Play(DeckPlanTopUp.Buttons.LidlEnd), Show(DeckPlanTopUp.Media.Lidl), UntilContentEnds, Home);
        Named(DeckPlanTopUp.Buttons.Win, "Nach Spiel (Sieg)");
        Named(DeckPlanTopUp.Buttons.Loss, "Nach Spiel (Niederlage)");
    }
}
