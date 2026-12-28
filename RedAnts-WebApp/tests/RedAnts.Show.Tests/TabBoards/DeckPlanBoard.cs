using RedAnts.Show.Domain;
using RedAnts.Show.Features.Music;
using RedAnts.Show.Infrastructure.Content;

namespace RedAnts.Show.Tests.TabBoards;

// Das Bord, wie es in der Wolke steht, bevor die Spieltags-Belegung darüberläuft: dieselben
// Kennungen, dieselben Musikstücke, dieselben festen Funktionen. Ein frisch gebautes Bord aus
// `TabBoardStart` hat keine Musik, darum wird hier nachgestellt, was wirklich da ist.
public static class DeckPlanBoard
{
    public const string Lupl = TabBoardStart.Lupl;

    public static IReadOnlyList<MusicItem> Music { get; } =
    [
        new("m-gewinn", "Gewinnspiel Werbung", "Pause", 1, false),
        new("m-best", "Best Player", "Spiel", 1, false),
    ];

    public static LedMediaLibrary Library(params string[] names) =>
        new(names.Select(name => new LedMedium(ButtonIds.Slug(name), name, LedMediaKinds.Clip, "k-" + name)).ToList());

    public static LedMediaLibrary Media() => Library([.. DeckPlanMedia.All, DeckPlanMedia.Partners]);

    public static TabBoard Stored()
    {
        var buttons = new List<BoardButton>();

        void Song(string id, string label, string music, bool luplOnly = false, bool perLeague = false)
        {
            var button = new BoardButton(id, label, DeckKey.DefaultColor, new ButtonAction(KeyKinds.Music, music),
                Leagues: luplOnly ? [Lupl] : null);
            buttons.Add(perLeague
                ? button with
                {
                    PerLeague = new Dictionary<string, ButtonAction>(StringComparer.OrdinalIgnoreCase)
                    {
                        [TabBoardStart.U21] = new(KeyKinds.Music, music + "-u21"),
                        [TabBoardStart.U17] = new(KeyKinds.Music, music + "-u17"),
                        [TabBoardStart.FirstLeague] = new(KeyKinds.Music, music + "-liga1"),
                    },
                }
                : button);
        }

        void Fixed(string id, string label, string special, string? music = null) =>
            buttons.Add(new BoardButton(id, label, DeckKey.DefaultColor,
                new ButtonAction(KeyKinds.Special, Special: special,
                    Steps: music is null ? null : [new KeyStep(KeyActions.MusicPlay, music)])));

        void Run(string id, string label, params KeyStep[] steps) =>
            buttons.Add(new BoardButton(id, label, DeckKey.DefaultColor, new ButtonAction(KeyKinds.Steps, Steps: steps)));

        Song(TabBoardPhases.Warmup, "Aufwärmmusik", "m-warm");
        Song(TabBoardPhases.Gastro, "Gastro Werbung", "m-gastro");
        Run(TabBoardPhases.Raffle, "Gewinnspiel Werbung");
        Song(DeckPlanButtons.Mobiliar.Id, "Mobiliar Unihockey", "m-mobiliar", luplOnly: true);
        Song("wartesong-bis-teams-bereit", "Wartesong bis Teams bereit", "m-wait", perLeague: true);
        Song(TabBoardPhases.LidlWelcome, "LIDL Welcome", "m-lidl-welcome", luplOnly: true);
        Song(DeckPlanButtons.Entrance.Id, "Einlaufmusik", "m-entry", perLeague: true);
        Song("torbeschwoerung", "Torbeschwörung", "m-torbeschwoerung", perLeague: true);
        Song("bully", "Bully", "m-bully", perLeague: true);
        Fixed(TabBoardPhases.StartingSix(false), "Starting Six Gegner", SpecialKey.Starting6Away, "m-six-away");
        Fixed(TabBoardPhases.StartingSix(true), "Starting Six Red Ants", SpecialKey.Starting6Home, "m-six-home");
        Fixed("kadervorstellung-gast", "Kadervorstellung Gast", SpecialKey.SquadIntroAway);
        Fixed("kadervorstellung-red-ants", "Kadervorstellung Red Ants", SpecialKey.SquadIntroHome);

        Song(TabBoardPhases.Interruption, "Spielunterbruch", "m-stop");
        Fixed(TabBoardPhases.InterruptionAuto, "Spielunterbruch automatisch", SpecialKey.AutoBreakMusic);
        Fixed(TabBoardPhases.GoalNow(true), "Tor sofort Red Ants", SpecialKey.GoalHome, "m-goal-home");
        Fixed(TabBoardPhases.GoalNow(false), "Tor sofort Gegner", SpecialKey.GoalAway, "m-goal-away");
        Fixed(TabBoardPhases.GoalSpeaker(true), "Tor Speaker Red Ants", SpecialKey.GoalSpeakerHome);
        Fixed(TabBoardPhases.GoalSpeaker(false), "Tor Speaker Gegner", SpecialKey.GoalSpeakerAway);
        Fixed(TabBoardPhases.PenaltyNow(true), "Strafe sofort Red Ants", SpecialKey.PenaltyHome, "m-pen-home");
        Fixed(TabBoardPhases.PenaltyNow(false), "Strafe sofort Gegner", SpecialKey.PenaltyAway, "m-pen-away");
        Fixed(TabBoardPhases.PenaltySpeaker(true), "Strafe Speaker Red Ants", SpecialKey.PenaltySpeakerHome);
        Fixed(TabBoardPhases.PenaltySpeaker(false), "Strafe Speaker Gegner", SpecialKey.PenaltySpeakerAway);
        Fixed("big-save-red-ants", "Big Save Red Ants", SpecialKey.BigSaveHome);
        Run(TabBoardPhases.Timeout(true), "Timeout Red Ants",
            new KeyStep(KeyActions.MusicPlay, "m-timeout"),
            new KeyStep(KeyActions.VmixShow, "title:timeout", Event: "timeout", Side: "home"));
        Run(TabBoardPhases.Timeout(false), "Timeout Gegner",
            new KeyStep(KeyActions.MusicPlay, "m-timeout"),
            new KeyStep(KeyActions.VmixShow, "title:timeout", Event: "timeout", Side: "away"));
        Run(TabBoardPhases.EmptyNet(true), "Empty Net Red Ants");
        Run(TabBoardPhases.EmptyNet(false), "Empty Net Gegner");

        Song(TabBoardPhases.LidlBreak, "LIDL Pause", "m-lidl-break", luplOnly: true);
        Song(TabBoardPhases.BreakMusic, "Musik während Pause", "m-break");
        Fixed(TabBoardPhases.BestHome, "Best Player Red Ants", SpecialKey.BestPlayerHome);
        Fixed(TabBoardPhases.BestAway, "Best Player Gegner", SpecialKey.BestPlayerAway);
        Song(TabBoardPhases.LidlEnd, "LIDL Ende", "m-lidl-end", luplOnly: true);
        Song(TabBoardPhases.AfterMusic, "Musik nach dem Spiel", "m-win");
        Song(DeckPlanButtons.Loss.Id, "Nach dem Spiel (Niederlage Red Ants)", "m-loss");

        var xl = new BoardDeck(TabBoardStart.XlDeck, "Streamdeck XL (Tabs)", 8, 4, PanicKey: 25, BackKey: 17);
        var mk2 = new BoardDeck(TabBoardStart.Mk2Deck, "Streamdeck Mk2", 5, 3, PanicKey: 11, BackKey: 1);
        return new TabBoard(TabBoardStart.Leagues, buttons, [], [xl, mk2]);
    }
}
