using RedAnts.Show.Domain;
using RedAnts.Show.Features.Music;
using Planned = RedAnts.Show.Infrastructure.Content.DeckPlanButtons;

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
    public const string Version = "5-spieltag";

    public const int PictureMs = 20000;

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

    KeyStep? Play(PlannedButton wanted) =>
        MusicOf(wanted) is { } id ? new KeyStep(KeyActions.MusicPlay, id) : null;

    // Die eigene Musik der Taste. Hat die Taste selbst keine, bleibt der Platz dafür trotzdem
    // stehen: die Liga-Fassungen bringen ihre eigene mit, und ohne diesen Platz fiele sie weg.
    KeyStep OwnMusic(PlannedButton wanted) => Play(wanted) ?? Gap;

    static KeyStep Gap => new(KeyActions.MusicPlay);

    static bool IsGap(KeyStep step) => step.Action == KeyActions.MusicPlay && step.Target is null or "";

    KeyStep? PlayTrack(string name) =>
        DeckPlanTopUp.Track(_music, name) is { } track ? new KeyStep(KeyActions.MusicPlay, track.Id) : null;

    string? MusicOf(PlannedButton wanted) => Find(wanted) is { } button ? MusicIn(button.Action) : null;

    static string? MusicIn(ButtonAction action) =>
        action.MusicId ?? action.Sequence.FirstOrDefault(s => s.Action == KeyActions.MusicPlay)?.Target;

    static KeyStep[] Steps(params KeyStep?[] steps) => steps.OfType<KeyStep>().ToArray();

    BoardButton? Find(PlannedButton wanted) => wanted.In(_buttons);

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
    void Sequence(PlannedButton wanted, string color, params KeyStep?[] steps)
    {
        var planned = Steps(steps);
        Rework(Find(wanted), b => b with
        {
            Label = wanted.Label,
            Color = color,
            Action = new ButtonAction(KeyKinds.Steps, Steps: Played(planned, MusicIn(b.Action)), Livestream: b.Action.Livestream, Led: b.Action.Led),
            PerLeague = b.PerLeague?.ToDictionary(
                v => v.Key,
                v => new ButtonAction(KeyKinds.Steps, Steps: Played(planned, MusicIn(v.Value)), Livestream: v.Value.Livestream, Led: v.Value.Led),
                StringComparer.OrdinalIgnoreCase),
        });
    }

    // Jede Liga bekommt dieselben Schritte mit ihrer eigenen Musik. Wo keine da ist, fällt der
    // Platz dafür weg, statt eine Taste ohne Ziel zu hinterlassen.
    static KeyStep[] Played(IReadOnlyList<KeyStep> steps, string? music) =>
    [
        .. steps
            .Select(step => step.Action == KeyActions.MusicPlay && (IsGap(step) || music is not null)
                ? step with { Target = music ?? step.Target }
                : step)
            .Where(step => !IsGap(step)),
    ];

    void Named(PlannedButton wanted) => Rework(Find(wanted), b => b with { Label = wanted.Label });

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

    // Gibt es die Taste schon, bekommt sie die neuen Befehle; sonst entsteht sie.
    void Set(PlannedButton wanted, string color, string category, IReadOnlyList<string>? leagues, params KeyStep?[] steps)
    {
        if (Find(wanted) is not null)
        {
            Sequence(wanted, color, steps);
            return;
        }
        _buttons.Add(new BoardButton(wanted.Id, wanted.Label, color,
            new ButtonAction(KeyKinds.Steps, Steps: Steps(steps)), Category: category, Leagues: leagues));
    }

    void BeforeGame()
    {
        Named(Planned.Warmup);
        Sequence(Planned.Gastro, TabBoardPhases.Open,
            Animation(DeckPlanTopUp.GastroClip), OwnMusic(Planned.Gastro), UntilMusicEnds, Home);
        Sequence(Planned.Raffle, TabBoardPhases.Open,
            Show(DeckPlanTopUp.Media.Raffle), PlayTrack(DeckPlanTopUp.RaffleMusicName), UntilContentEnds, Home);
        Set(Planned.Sponsors, TabBoardPhases.Open, TabBoardStart.Categories.Before, null,
            Play(Planned.BreakMusic), Loop(DeckPlanTopUp.Media.BeforeGame));
        Special(SpecialKey.SquadIntroAway, "Kadervorstellung Gast", TabBoardPhases.Away);
        Special(SpecialKey.SquadIntroHome, "Kadervorstellung Red Ants", TabBoardPhases.Home);

        Sequence(Planned.Mobiliar, TabBoardPhases.Open,
            OwnMusic(Planned.Mobiliar), Show(DeckPlanTopUp.Media.Mobiliar), UntilContentEnds, Home);
        Named(Planned.Waiting);
        Sequence(Planned.LidlWelcome, TabBoardPhases.Open,
            OwnMusic(Planned.LidlWelcome), Show(DeckPlanTopUp.Media.LidlStart), UntilContentEnds, Home);
        Sequence(Planned.Entrance, TabBoardPhases.Open,
            Animation(DeckPlanTopUp.NoiseClip), OwnMusic(Planned.Entrance));
        Named(Planned.Conjuring);
        Named(Planned.Bully);
    }

    void DuringGame()
    {
        Named(Planned.Interruption);
        foreach (var home in new[] { true, false })
        {
            var color = home ? TabBoardPhases.Home : TabBoardPhases.Away;
            var side = home ? "home" : "away";
            Special(home ? SpecialKey.GoalHome : SpecialKey.GoalAway, home ? "Tor RA" : "Tor Gast", color,
                Play(Planned.GoalOf(home)));
            Special(home ? SpecialKey.PenaltyHome : SpecialKey.PenaltyAway, home ? "Strafe RA" : "Strafe Gast", color,
                Play(Planned.PenaltyOf(home)));
            Special(home ? SpecialKey.GoalSpeakerHome : SpecialKey.GoalSpeakerAway, home ? "Tor Speaker RA" : "Tor Speaker Gast", color);
            Special(home ? SpecialKey.PenaltySpeakerHome : SpecialKey.PenaltySpeakerAway, home ? "Strafe Speaker RA" : "Strafe Speaker Gast", color);
            Sequence(Planned.TimeoutOf(home), color,
                OwnMusic(Planned.TimeoutOf(home)),
                new KeyStep(KeyActions.VmixShow, "title:timeout", Event: "timeout", Side: side),
                Show(DeckPlanTopUp.Media.Timeout));
            Set(Planned.EmptyNetOf(home), color, TabBoardPhases.Categories.During, null,
                new KeyStep(KeyActions.VmixShow, "title:emptynet", Event: "emptynet", Side: side));
        }
        Special(SpecialKey.BigSaveHome, "Big Save", TabBoardPhases.Home);
        Set(Planned.Adverts, TabBoardPhases.Open, TabBoardStart.Categories.Led, null, new KeyStep(KeyActions.LedAdverts));
    }

    // Der Ablauf einer Pause: Durchsage, Gastro, wahlweise das Gewinnspiel, danach die Schlaufe
    // der Sponsoren, die bis zum Abbruch läuft.
    KeyStep?[] BreakRun(bool raffle)
    {
        return
        [
            Play(Planned.LidlBreak), Show(DeckPlanTopUp.Media.Lidl), UntilMusicEnds,
            Animation(DeckPlanTopUp.GastroClip), Play(Planned.Gastro), UntilMusicEnds,
            raffle ? Show(DeckPlanTopUp.Media.Raffle) : null,
            raffle ? PlayTrack(DeckPlanTopUp.RaffleMusicName) : null,
            raffle ? UntilContentEnds : null,
            Play(Planned.BreakMusic), Loop(DeckPlanTopUp.Media.Loop),
        ];
    }

    void Breaks()
    {
        Named(Planned.LidlBreak);
        Set(Planned.BreakWithRaffle, TabBoardPhases.Open, TabBoardStart.Categories.Break,
            [TabBoardStart.Lupl], BreakRun(raffle: true));
        Set(Planned.BreakWithout, TabBoardPhases.Open, TabBoardStart.Categories.Break,
            null, BreakRun(raffle: false));
        Named(Planned.BreakMusic);
        Set(Planned.BreakTwoFirst, TabBoardPhases.Open, TabBoardStart.Categories.Break, null,
            Play(Planned.LidlBreak), Show(DeckPlanTopUp.Media.Lidl), UntilMusicEnds,
            Animation(DeckPlanTopUp.GastroClip), OwnMusic(Planned.Gastro), UntilMusicEnds, Home);
        Set(Planned.RaffleMusic, TabBoardPhases.Open, TabBoardStart.Categories.Break, null,
            Home, PlayTrack(DeckPlanTopUp.RaffleMusicName));
        Set(Planned.BreakTwoSecond, TabBoardPhases.Open, TabBoardStart.Categories.Break, null,
            Play(Planned.BreakMusic), Loop(DeckPlanTopUp.Media.Loop));
    }

    void AfterGame()
    {
        Special(SpecialKey.BestPlayerAway, "Best Player Gast", TabBoardPhases.Away, PlayTrack(DeckPlanTopUp.BestPlayerMusicName));
        Special(SpecialKey.BestPlayerHome, "Best Player RA", TabBoardPhases.Home, PlayTrack(DeckPlanTopUp.BestPlayerMusicName));
        Sequence(Planned.LidlEnd, TabBoardPhases.Open,
            OwnMusic(Planned.LidlEnd), Show(DeckPlanTopUp.Media.Lidl), UntilContentEnds, Home);
        Named(Planned.Win);
        Named(Planned.Loss);
    }
}
