using RedAnts.Show.Domain;
using RedAnts.Show.Features.Music;
using Media = RedAnts.Show.Infrastructure.Content.DeckPlanMedia;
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
    public const string Version = "12-spieltag";

    public const int PictureMs = 20000;

    public const string GastroClip = "gastro";
    public const string NoiseClip = "noise";
    public const string RaffleClip = "gewinnspiel";

    // Zwei Vorlagen statt einer: in der Halle zählt, wessen Auszeit läuft, und die Animation
    // sagt es mit der Farbe und dem Vereinszeichen.
    public static string TimeoutClip(bool home) => home ? "timeout-heim" : "timeout-gast";

    public const string RaffleMusicName = "Gewinnspiel";
    public const string LidlEndMusicName = "Lidl nach Spiel";


    // Fehlt ein Medium, wird nichts geschrieben: eine halbe Belegung wäre schlimmer als die alte.
    public static TabBoard? Fill(TabBoard board, LedMediaLibrary media, IReadOnlyList<MusicItem> music)
    {
        var plan = new DeckPlan(board, media, music);
        return plan.Complete ? plan.Build() : null;
    }

    public static IReadOnlyList<string> MissingMedia(LedMediaLibrary media) =>
        DeckPlanMedia.All.Where(name => Named(media, name) is null).ToList();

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

    // Die Pausenschlaufe: Fatpipe, Ochsner, Kempa, Update, dann der Partner-Block, und von
    // vorn. Der Block steht auf dem Screen still, während auf der Bande seine drei Partner
    // nacheinander laufen; das steckt im Medium und in seiner Bande, nicht in Schritten.
    IReadOnlyList<string> LoopMedia => [.. Media.BeforeGame, .. Present(Media.Partners, Media.Elpag)];

    IReadOnlyList<string> Present(params string[] names) =>
        names.Where(name => DeckPlanTopUp.Named(_media, name) is not null).Take(1).ToList();

    string MobiliarScreen => Screen(Media.MobiliarStill, Media.Mobiliar);

    string LidlScreen => Screen(Media.LidlStill, Media.Lidl);

    string Screen(string still, string clip) =>
        DeckPlanTopUp.Named(_media, still) is not null ? still : clip;

    KeyStep Show(string name) => new(KeyActions.LedMedium, KeyActions.MediumPrefix + Medium(name));

    static KeyStep Animation(string clip) => new(KeyActions.LedMedium, KeyActions.ClipPrefix + clip);

    static KeyStep Home => new(KeyActions.LedStop);

    // Stille vor dem Auftritt: was noch lief, hört auf, auch wenn die Taste selbst kein Stück
    // mitbringt. Der Wartesong soll nicht unter der LIDL-Werbung weiterlaufen.
    static KeyStep Silence => new(KeyActions.MusicStop);

    static KeyStep UntilMusicEnds => new(KeyActions.WaitForMusic);

    static KeyStep UntilContentEnds => new(KeyActions.WaitForContent);

    KeyStep Loop(IEnumerable<string> teile) =>
        new(KeyActions.LedLoop, KeyActions.LoopTarget(teile), DeckPlanTopUp.PictureMs);

    IEnumerable<string> Ids(IEnumerable<string> names) => names.Select(Medium);

    static string Clip(string clip) => KeyActions.ClipPrefix + clip;

    // Die Werbeschlaufe vor dem Spiel: die vier Tafeln, die Gastrokarte, in der obersten Liga
    // das Pausengewinnspiel, und am Schluss der Partner-Block.
    IEnumerable<string> WarmupParts(bool raffle) =>
    [
        .. Ids(Media.BeforeGame),
        Clip(DeckPlanTopUp.GastroClip),
        .. raffle ? new[] { Clip(DeckPlanTopUp.RaffleClip) } : [],
        .. Ids(Present(Media.Partners, Media.Elpag)),
    ];

    KeyStep? Play(PlannedButton wanted) =>
        MusicOf(wanted) is { } id ? new KeyStep(KeyActions.MusicPlay, id) : null;

    // Der Platz für die eigene Musik der Taste. Welches Stück es ist, trägt erst `Played` ein:
    // die Taste selbst oder, wo es sie gibt, die Fassung der Liga. Ein Platzhalter statt einer
    // festen Kennung, damit eine Folge daneben fremde Stücke nennen darf, ohne dass sie
    // überschrieben werden.
    static KeyStep OwnMusic => Gap;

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

    // Jede Liga bekommt dieselben Schritte mit ihrer eigenen Musik. Gefüllt wird nur der
    // Platzhalter: ein Schritt, der ein Stück nennt, meint dieses Stück und kein anderes, sonst
    // spielte die Pause dreimal dieselbe Durchsage. Ist keine Musik da, fällt der Platz weg.
    static KeyStep[] Played(IReadOnlyList<KeyStep> steps, string? music) =>
    [
        .. steps
            .Select(step => IsGap(step) && music is not null ? step with { Target = music } : step)
            .Where(step => !IsGap(step)),
    ];

    void Named(PlannedButton wanted) => Rework(Find(wanted), b => b with { Label = wanted.Label });

    void Special(string special, string label, string color, params KeyStep?[] steps)
    {
        var planned = Steps(steps);
        Rework(FindSpecial(special), b => b with
        {
            Label = label,
            Color = color,
            Action = b.Action with { Steps = planned.Length > 0 ? Played(planned, MusicIn(b.Action)) : b.Action.Steps },
        });
    }

    // Eine Taste, die in der obersten Liga mehr zeigt als in den anderen: das Pausengewinnspiel
    // gibt es nur dort. Der Grundbefehl gilt für die L-UPL, die übrigen Ligen bekommen ihre
    // eigene Fassung, auch wenn die Taste bisher gar keine hatte.
    void Leagued(PlannedButton wanted, string color, Func<bool, KeyStep?[]> steps)
    {
        if (Find(wanted) is null)
            _buttons.Add(new BoardButton(wanted.Id, wanted.Label, color,
                new ButtonAction(KeyKinds.Steps, Steps: Steps(steps(true))), Category: TabBoardStart.Categories.Before));
        Rework(Find(wanted), b => b with
        {
            Label = wanted.Label,
            Color = color,
            Action = new ButtonAction(KeyKinds.Steps, Steps: Played(Steps(steps(true)), MusicIn(b.Action)),
                Livestream: b.Action.Livestream, Led: b.Action.Led),
            PerLeague = TabBoardStart.Leagues
                .Where(league => !league.Id.Equals(TabBoardStart.Lupl, StringComparison.OrdinalIgnoreCase))
                .ToDictionary(
                    league => league.Id,
                    league => new ButtonAction(KeyKinds.Steps,
                        Steps: Played(Steps(steps(false)), MusicIn(Variant(b, league.Id)))),
                    StringComparer.OrdinalIgnoreCase),
        });
    }

    static ButtonAction Variant(BoardButton button, string league) =>
        button.PerLeague is { } leagues && leagues.TryGetValue(league, out var own) ? own : button.Action;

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
        // Aufwärmen trägt die Werbung der ganzen Vorrunde: die eigene Musik dazu, und auf der
        // Wand läuft die Schlaufe, bis etwas anderes kommt.
        Leagued(Planned.Warmup, TabBoardPhases.Open,
            raffle => [OwnMusic, Loop(WarmupParts(raffle))]);
        Sequence(Planned.Gastro, TabBoardPhases.Open,
            Animation(DeckPlanTopUp.GastroClip), OwnMusic, UntilMusicEnds, Home);
        Sequence(Planned.Raffle, TabBoardPhases.Open,
            Animation(DeckPlanTopUp.RaffleClip), PlayTrack(DeckPlanTopUp.RaffleMusicName), UntilMusicEnds, Home);
        Leagued(Planned.Sponsors, TabBoardPhases.Open,
            raffle => [Loop(WarmupParts(raffle))]);
        Special(SpecialKey.SquadIntroAway, "Kadervorstellung Gast", TabBoardPhases.Away);
        Special(SpecialKey.SquadIntroHome, "Kadervorstellung Red Ants", TabBoardPhases.Home);

        Sequence(Planned.Mobiliar, TabBoardPhases.Open,
            OwnMusic, Show(MobiliarScreen), UntilContentEnds, Home);
        Named(Planned.Waiting);
        Sequence(Planned.LidlWelcome, TabBoardPhases.Open,
            Silence, OwnMusic, Show(Media.LidlStart), UntilContentEnds, Home);
        Sequence(Planned.Entrance, TabBoardPhases.Open,
            Animation(DeckPlanTopUp.NoiseClip), OwnMusic);
        Sequence(Planned.Conjuring, TabBoardPhases.Open, OwnMusic, Home);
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
            Special(home ? SpecialKey.GoalSpeakerHome : SpecialKey.GoalSpeakerAway, "Tor Speaker", color);
            Special(home ? SpecialKey.PenaltySpeakerHome : SpecialKey.PenaltySpeakerAway, "Strafe Speaker", color);
            Sequence(Planned.TimeoutOf(home), color,
                OwnMusic,
                new KeyStep(KeyActions.VmixShow, "title:timeout", Event: "timeout", Side: side),
                Animation(DeckPlanTopUp.TimeoutClip(home)));
            Set(Planned.EmptyNetOf(home), color, TabBoardPhases.Categories.During, null,
                new KeyStep(KeyActions.VmixShow, "title:emptynet", Event: "emptynet", Side: side));
        }
        Special(SpecialKey.BigSaveHome, "Big Save", TabBoardPhases.Home);
        Set(Planned.Adverts, TabBoardPhases.Open, TabBoardStart.Categories.Led, null,
            new KeyStep(KeyActions.LedAdverts, KeyActions.LoopTarget(Ids(LoopMedia)), DeckPlanTopUp.PictureMs));
    }

    // Der Ablauf einer Pause: Durchsage, Gastro, in der obersten Liga das Gewinnspiel, danach
    // die Schlaufe der Sponsoren, die bis zum Abbruch läuft. Die zweite Pause ist in zwei
    // Tasten geteilt, darum endet ihr erster Teil nicht in der Schlaufe, sondern beim Grundbild.
    KeyStep?[] BreakRun(bool raffle) => [.. BreakSteps(raffle), Play(Planned.BreakMusic), Loop(Ids(LoopMedia))];

    KeyStep?[] BreakPart(bool raffle) => [.. BreakSteps(raffle), Home];

    KeyStep?[] BreakSteps(bool raffle) =>
    [
        Play(Planned.LidlBreak), Show(LidlScreen), UntilMusicEnds,
        Animation(DeckPlanTopUp.GastroClip), Play(Planned.Gastro), UntilMusicEnds,
        raffle ? Animation(DeckPlanTopUp.RaffleClip) : null,
        raffle ? PlayTrack(DeckPlanTopUp.RaffleMusicName) : null,
        raffle ? UntilMusicEnds : null,
    ];

    void Breaks()
    {
        Sequence(Planned.LidlBreak, TabBoardPhases.Open,
            OwnMusic, Show(LidlScreen), UntilContentEnds, Home);
        Leagued(Planned.BreakWithRaffle, TabBoardPhases.Open, BreakRun);
        // Die zweite Pause ohne Gewinnspiel: das lief schon in der ersten.
        Set(Planned.BreakTwoFirst, TabBoardPhases.Open, TabBoardStart.Categories.Break, null, BreakPart(raffle: false));
        // Die Musik der Pause bringt ihre Schlaufe mit: wer sie drückt, will nicht nur Ton,
        // sondern auch wieder Werbung auf der Wand.
        Sequence(Planned.BreakMusic, TabBoardPhases.Open, OwnMusic, Loop(Ids(LoopMedia)));
        Sequence(Planned.RaffleMusic, TabBoardPhases.Open, Home, OwnMusic);
        Set(Planned.BreakTwoSecond, TabBoardPhases.Open, TabBoardStart.Categories.Break, null,
            Play(Planned.BreakMusic), Loop(Ids(LoopMedia)));
    }

    void AfterGame()
    {
        // Best Player: zuerst steht die Werbung auf Screen und Bande, und erst wenn der
        // Bediener die Spielerin wählt, gehört ihr der Screen.
        foreach (var home in new[] { false, true })
            Special(home ? SpecialKey.BestPlayerHome : SpecialKey.BestPlayerAway, "Best Player",
                home ? TabBoardPhases.Home : TabBoardPhases.Away,
                OwnMusic, ShowIfThere(Media.BestPlayerAd));
        Sequence(Planned.LidlEnd, TabBoardPhases.Open,
            OwnMusic, Show(Media.Lidl), UntilContentEnds, Home);
        // Nach dem Spiel läuft immer zuerst die Werbung von LIDL, danach das Stück der Taste
        // und die Schlaufe, die bis zum Abbruch weiterläuft.
        foreach (var key in new[] { Planned.Win, Planned.Loss })
            Sequence(key, TabBoardPhases.Open,
                PlayTrack(DeckPlanTopUp.LidlEndMusicName), Show(Media.Lidl), UntilMusicEnds,
                OwnMusic, Loop(Ids(LoopMedia)));
    }

    // Ein Medium, das es vielleicht noch nicht gibt: fehlt es, bleibt der Schritt weg, statt
    // die ganze Belegung zu verhindern.
    KeyStep? ShowIfThere(string name) => DeckPlanTopUp.Named(_media, name) is not null ? Show(name) : null;
}
