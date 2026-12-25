using RedAnts.Show.Domain;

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

        // Es kann zwei Tasten mit derselben festen Funktion geben, etwa «Starting 6» aus den
        // alten Deckseiten und die Taste der Reihe «Einlaufen» mit ihrer Musik. Wo die Kennung
        // bekannt ist, gilt sie, und die Funktion ist nur der Rückfall.
        string? Named(string id) => board.Button(id)?.Id;
        string? Of(string special) =>
            board.Buttons.FirstOrDefault(b => b.Action.Kind == KeyKinds.Special && b.Action.Special == special)?.Id;

        BoardLayout Keys(params (int Number, string? Button)[] keys) =>
            new(Keys: keys
                .Where(k => k.Button is { Length: > 0 } && !deck.Reserved(k.Number) && board.Button(k.Button) is not null)
                .Select(k => new Placement(k.Number, k.Button!))
                .ToList());

        var entrance = new[]
        {
            Named(DeckPlanTopUp.Buttons.Mobiliar),
            Named("wartesong-bis-teams-bereit"),
            Named(DeckPlanTopUp.Buttons.LidlWelcome),
            Named(DeckPlanTopUp.Buttons.Entrance),
            Named("torbeschwoerung"),
            Named(TabBoardPhases.StartingSix(false)) ?? Of(SpecialKey.Starting6Away),
            Named(TabBoardPhases.StartingSix(true)) ?? Of(SpecialKey.Starting6Home),
            Named("bully"),
        }.OfType<string>().ToList();

        var before = Keys(
            (1, Named(DeckPlanTopUp.Buttons.Warmup)),
            (2, Named(DeckPlanTopUp.Buttons.Gastro)),
            (3, Named(DeckPlanTopUp.Buttons.Raffle)),
            (4, Named(DeckPlanTopUp.Buttons.Sponsors)),
            (5, Of(SpecialKey.SquadIntroAway)),
            (6, Of(SpecialKey.SquadIntroHome))) with
        {
            Runs = entrance.Count > 0
                ? [new NumberedRun(TabBoardPhases.Entrance, "Einlaufen", SecondRow, entrance)]
                : [],
        };

        var during = Keys(
            (7, Of(SpecialKey.AutoBreakMusic) ?? Named(TabBoardPhases.InterruptionAuto)),
            (8, Named(TabBoardPhases.Interruption)),
            (9, Of(SpecialKey.GoalHome)),
            (10, Of(SpecialKey.GoalSpeakerHome)),
            (11, Of(SpecialKey.PenaltyHome)),
            (12, Of(SpecialKey.PenaltySpeakerHome)),
            (13, Of(SpecialKey.PenaltySpeakerAway)),
            (14, Of(SpecialKey.PenaltyAway)),
            (15, Of(SpecialKey.GoalSpeakerAway)),
            (16, Of(SpecialKey.GoalAway)),
            (18, Named(TabBoardPhases.Timeout(true))),
            (19, Named(TabBoardPhases.EmptyNet(true))),
            (20, Of(SpecialKey.BigSaveHome)),
            (21, Named(TabBoardPhases.Timeout(false))),
            (22, Named(TabBoardPhases.EmptyNet(false))),
            (23, Named(DeckPlanTopUp.Buttons.Adverts)));

        var firstBreak = Keys(
            (1, Named(DeckPlanTopUp.Buttons.BreakWithRaffle)),
            (2, Named(DeckPlanTopUp.Buttons.BreakWithout)),
            (3, Named(DeckPlanTopUp.Buttons.BreakMusic)));

        var secondBreak = Keys(
            (1, Named(DeckPlanTopUp.Buttons.BreakWithout)),
            (2, Named(DeckPlanTopUp.Buttons.BreakTwoFirst)),
            (3, Named(DeckPlanTopUp.Buttons.RaffleMusic)),
            (4, Named(DeckPlanTopUp.Buttons.BreakTwoSecond)));

        var after = Keys(
            (1, Of(SpecialKey.BestPlayerAway)),
            (2, Of(SpecialKey.BestPlayerHome)),
            (3, Named(DeckPlanTopUp.Buttons.LidlEnd)),
            (4, Named(DeckPlanTopUp.Buttons.Win)),
            (5, Named(DeckPlanTopUp.Buttons.Loss)));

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
