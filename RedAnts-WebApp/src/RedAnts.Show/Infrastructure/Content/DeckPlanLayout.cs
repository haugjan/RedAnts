using RedAnts.Show.Domain;
using Planned = RedAnts.Show.Infrastructure.Content.DeckPlanButtons;

namespace RedAnts.Show.Infrastructure.Content;

// Wo die Tasten auf dem Streamdeck XL liegen. Das Raster ist 8 × 4: die erste Reihe 1 bis 8, die
// zweite 9 bis 16, die dritte 17 bis 24 mit «Zurück» auf 17, die vierte 25 bis 32 mit PANIC auf 25.
// Die Reihe «Einlaufen» ist durchnummeriert und rückt zusammen, wo eine Liga eine Taste nicht hat.
public static class DeckPlanLayout
{
    public const int SecondRow = 9;

    public static IReadOnlyList<TabLayout> Of(TabBoard board)
    {
        var deck = board.Deck(TabBoardStart.XlDeck);
        if (deck is null) return board.Layouts;

        // Eine Taste wird über ihre bekannten Namen gesucht, eine feste Funktion über die
        // Funktion selbst. Gibt es zwei Tasten mit derselben Funktion, etwa «Starting 6» aus den
        // alten Deckseiten und die Taste der Reihe «Einlaufen», gilt die mit dem bekannten Namen.
        string? Key(PlannedButton wanted) => wanted.In(board.Buttons)?.Id;
        string? Of(string special) =>
            board.Buttons.FirstOrDefault(b => b.Action.Kind == KeyKinds.Special && b.Action.Special == special)?.Id;

        BoardLayout Keys(params (int Number, string? Button)[] keys) =>
            new(Keys: keys
                .Where(k => k.Button is { Length: > 0 } && !deck.Reserved(k.Number) && board.Button(k.Button) is not null)
                .Select(k => new Placement(k.Number, k.Button!))
                .ToList());

        var entrance = new[]
        {
            Key(Planned.Mobiliar),
            Key(Planned.Waiting),
            Key(Planned.LidlWelcome),
            Key(Planned.Entrance),
            Key(Planned.Conjuring),
            Key(Planned.StartingSixOf(false)) ?? Of(SpecialKey.Starting6Away),
            Key(Planned.StartingSixOf(true)) ?? Of(SpecialKey.Starting6Home),
            Key(Planned.Bully),
        }.OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        var before = Keys(
            (1, Key(Planned.Warmup)),
            (2, Key(Planned.Gastro)),
            (3, Key(Planned.Raffle)),
            (4, Key(Planned.Sponsors)),
            (5, Of(SpecialKey.SquadIntroAway)),
            (6, Of(SpecialKey.SquadIntroHome))) with
        {
            Runs = entrance.Count > 0
                ? [new NumberedRun(TabBoardPhases.Entrance, "Einlaufen", SecondRow, entrance)]
                : [],
        };

        var during = Keys(
            (7, Of(SpecialKey.AutoBreakMusic)),
            (8, Key(Planned.Interruption)),
            (9, Of(SpecialKey.GoalHome)),
            (10, Of(SpecialKey.GoalSpeakerHome)),
            (11, Of(SpecialKey.PenaltyHome)),
            (12, Of(SpecialKey.PenaltySpeakerHome)),
            (13, Of(SpecialKey.PenaltySpeakerAway)),
            (14, Of(SpecialKey.PenaltyAway)),
            (15, Of(SpecialKey.GoalSpeakerAway)),
            (16, Of(SpecialKey.GoalAway)),
            (18, Key(Planned.TimeoutOf(true))),
            (19, Key(Planned.EmptyNetOf(true))),
            (20, Of(SpecialKey.BigSaveHome)),
            (21, Key(Planned.TimeoutOf(false))),
            (22, Key(Planned.EmptyNetOf(false))),
            (23, Key(Planned.Adverts)));

        var firstBreak = Keys(
            (1, Key(Planned.BreakWithRaffle)),
            (2, Key(Planned.BreakWithout)),
            (3, Key(Planned.BreakMusic)));

        var secondBreak = Keys(
            (1, Key(Planned.BreakWithout)),
            (2, Key(Planned.BreakTwoFirst)),
            (3, Key(Planned.RaffleMusic)),
            (4, Key(Planned.BreakTwoSecond)));

        var after = Keys(
            (1, Of(SpecialKey.BestPlayerAway)),
            (2, Of(SpecialKey.BestPlayerHome)),
            (3, Key(Planned.LidlEnd)),
            (4, Key(Planned.Win)),
            (5, Key(Planned.Loss)));

        var planned = new List<TabLayout>
        {
            new(deck.Id, BoardTabs.Before, before),
            new(deck.Id, BoardTabs.During, during),
            new(deck.Id, BoardTabs.Break, firstBreak),
            new(deck.Id, BoardTabs.SecondBreak, secondBreak),
            new(deck.Id, BoardTabs.After, after),
        };

        // Das Sound-Deck spiegelt das grosse: was dort neu liegt, muss auch hier neu liegen,
        // sonst zeigt es eine Belegung, die es nicht mehr gibt.
        var sound = board.Deck(TabBoardUpgrades.SoundDeckId);
        var rest = board.Layouts
            .Where(l => !Replaces(l, deck.Id, planned) && (sound is null || !l.DeckId.Equals(sound.Id, StringComparison.OrdinalIgnoreCase)))
            .ToList();
        var mirrored = sound is null
            ? []
            : planned
                .Select(l => new { l.Tab, Layout = TabBoardUpgrades.Audible(board with { Layouts = planned }, l.Layout) })
                .Where(l => l.Layout is not null)
                .Select(l => new TabLayout(sound.Id, l.Tab, l.Layout!))
                .ToList();

        return [.. rest, .. planned, .. mirrored];
    }

    static bool Replaces(TabLayout layout, string deckId, IReadOnlyList<TabLayout> planned) =>
        layout.DeckId.Equals(deckId, StringComparison.OrdinalIgnoreCase)
        && planned.Any(p => p.Tab == layout.Tab);
}
