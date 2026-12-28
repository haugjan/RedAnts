using RedAnts.Show.Domain;
using RedAnts.Show.Features.Music;
using RedAnts.Show.Infrastructure.Content;
using Xunit;

namespace RedAnts.Show.Tests.TabBoards;

public class DeckPlanTests
{
    static LedMediaLibrary Full() => DeckPlanBoard.Media();

    static IReadOnlyList<MusicItem> Music => DeckPlanBoard.Music;

    static TabBoard Shipped() => DeckPlanBoard.Stored();

    static TabBoard Planned() => DeckPlanTopUp.Fill(Shipped(), Full(), Music)!;

    static IReadOnlyList<(string Action, string? Target)> StepsOf(TabBoard board, string buttonId) =>
        board.Button(buttonId)!.Action.Sequence.Select(step => (step.Action, step.Target)).ToList();

    [Fact]
    public void Without_all_media_nothing_is_written() =>
        Assert.Null(DeckPlanTopUp.Fill(Shipped(), DeckPlanBoard.Library("LIDL", "Kempa"), Music));

    [Fact]
    public void The_plan_keeps_the_board_valid()
    {
        var board = Planned();

        board.Validated();
    }

    [Fact]
    public void Every_tab_of_the_big_deck_is_laid_out()
    {
        var board = Planned();

        foreach (var tab in new[] { BoardTabs.Before, BoardTabs.During, BoardTabs.Break, BoardTabs.SecondBreak, BoardTabs.After })
            Assert.NotEmpty(board.LayoutFor(TabBoardStart.XlDeck, tab).ButtonIds);
    }

    // Gastro und Gewinnspiel haben keine eigene Taste mehr: sie laufen in der Schlaufe, die
    // «Aufwärmen» und «Sponsorenvideos» auf die Wand legen.
    [Fact]
    public void The_first_row_before_the_game_runs_from_warming_up_to_the_two_squads()
    {
        var board = Planned();
        var layout = board.LayoutFor(TabBoardStart.XlDeck, BoardTabs.Before);

        Assert.Equal(DeckPlanButtons.Warmup.Id, layout.PlacementAt(1)!.Button);
        Assert.Equal(DeckPlanButtons.Sponsors.Id, layout.PlacementAt(2)!.Button);
        Assert.Equal(SpecialKey.SquadIntroAway, board.Button(layout.PlacementAt(3)!.Button)!.Action.Special);
        Assert.Equal(SpecialKey.SquadIntroHome, board.Button(layout.PlacementAt(4)!.Button)!.Action.Special);
        Assert.DoesNotContain(layout.Placements, placed => placed.Button == DeckPlanButtons.Gastro.Id);
    }

    // Die Aufwärmschlaufe trägt die Werbung der Vorrunde, in der obersten Liga mit dem
    // Pausengewinnspiel und sonst ohne.
    [Fact]
    public void Warming_up_loops_the_adverts_and_keeps_the_raffle_to_the_top_league()
    {
        var key = Planned().Button(DeckPlanButtons.Warmup.Id)!;
        var schlaufe = key.Action.Sequence.Single(step => step.Action == KeyActions.LedLoop).Target;

        Assert.Equal("schleife:fp-screen,ochsner,kempa,update,vorlage:gastro,vorlage:gewinnspiel,partner-block", schlaufe);
        Assert.Equal(KeyActions.MusicPlay, key.Action.Sequence[0].Action);
        Assert.DoesNotContain("vorlage:gewinnspiel",
            key.PerLeague![TabBoardStart.U17].Sequence.Single(step => step.Action == KeyActions.LedLoop).Target);
    }

    [Fact]
    public void The_entrance_keeps_its_numbered_row_in_the_second_line()
    {
        var run = Assert.Single(Planned().LayoutFor(TabBoardStart.XlDeck, BoardTabs.Before).Sequences);

        Assert.Equal(DeckPlanLayout.SecondRow, run.Start);
        Assert.Equal(8, run.Buttons.Count);
        Assert.Equal(DeckPlanButtons.Mobiliar.Id, run.Buttons[0]);
        Assert.Equal(TabBoardPhases.StartingSix(false), run.Buttons[5]);
        Assert.Equal(TabBoardPhases.StartingSix(true), run.Buttons[6]);
        Assert.Equal("bully", run.Buttons[7]);
    }

    // Zwei Tasten können dieselbe feste Funktion haben; in die Reihe «Einlaufen» gehört die mit
    // der Musik der Liga, nicht die aus den alten Deckseiten.
    [Fact]
    public void The_entrance_takes_the_starting_six_that_carries_its_music()
    {
        var stored = DeckPlanBoard.Stored();
        var board = DeckPlanTopUp.Fill(stored with
        {
            Buttons = [.. stored.Buttons, new BoardButton("starting-6-gast", "Starting 6 Gast", "#000",
                new ButtonAction(KeyKinds.Special, Special: SpecialKey.Starting6Away))],
        }, Full(), Music)!;

        var run = Assert.Single(board.LayoutFor(TabBoardStart.XlDeck, BoardTabs.Before).Sequences);

        Assert.Equal(TabBoardPhases.StartingSix(false), run.Buttons[5]);
    }

    [Fact]
    public void The_two_sides_of_the_game_sit_opposite_each_other()
    {
        var board = Planned();
        var layout = board.LayoutFor(TabBoardStart.XlDeck, BoardTabs.During);
        string Special(int number) => board.Button(layout.PlacementAt(number)!.Button)!.Action.Special!;

        Assert.Equal(SpecialKey.GoalHome, Special(9));
        Assert.Equal(SpecialKey.GoalSpeakerHome, Special(10));
        Assert.Equal(SpecialKey.PenaltyHome, Special(11));
        Assert.Equal(SpecialKey.PenaltySpeakerHome, Special(12));
        Assert.Equal(SpecialKey.PenaltySpeakerAway, Special(13));
        Assert.Equal(SpecialKey.PenaltyAway, Special(14));
        Assert.Equal(SpecialKey.GoalSpeakerAway, Special(15));
        Assert.Equal(SpecialKey.GoalAway, Special(16));
    }

    [Fact]
    public void The_third_row_carries_timeout_empty_net_big_save_and_the_advert_loop()
    {
        var board = Planned();
        var layout = board.LayoutFor(TabBoardStart.XlDeck, BoardTabs.During);

        Assert.Equal(TabBoardPhases.Timeout(true), layout.PlacementAt(18)!.Button);
        Assert.Equal(TabBoardPhases.EmptyNet(true), layout.PlacementAt(19)!.Button);
        Assert.Equal(SpecialKey.BigSaveHome, board.Button(layout.PlacementAt(20)!.Button)!.Action.Special);
        Assert.Equal(TabBoardPhases.Timeout(false), layout.PlacementAt(21)!.Button);
        Assert.Equal(TabBoardPhases.EmptyNet(false), layout.PlacementAt(22)!.Button);
        Assert.Equal(DeckPlanButtons.Adverts.Id, layout.PlacementAt(23)!.Button);
        Assert.Equal(KeyActions.LedAdverts, StepsOf(board, DeckPlanButtons.Adverts.Id).Single().Action);
    }

    [Fact]
    public void Nothing_lies_on_back_or_panic()
    {
        var board = Planned();
        var deck = board.Deck(TabBoardStart.XlDeck)!;

        foreach (var tab in BoardTabs.All)
        {
            var layout = board.LayoutFor(deck.Id, tab.Id);
            Assert.DoesNotContain(layout.Placements, p => deck.Reserved(p.Number));
            Assert.DoesNotContain(layout.Sequences.SelectMany(r => r.Footprint), deck.Reserved);
        }
    }

    // Die Pause braucht keine Zahl: sie wartet dreimal auf das Ende eines Stücks, auf die
    // Durchsage, die Gastro-Musik und die Gewinnspiel-Ansage. Nur das Standbild der Schlaufe
    // hat eine.
    [Fact]
    public void The_break_waits_for_the_music_instead_of_for_a_number()
    {
        var board = Planned();

        Assert.Equal(
        [
            (KeyActions.MusicPlay, "m-lidl-break"),
            (KeyActions.LedMedium, "medium:lidl"),
            (KeyActions.WaitForMusic, null),
            (KeyActions.LedMedium, "vorlage:gastro"),
            (KeyActions.MusicPlay, "m-gastro"),
            (KeyActions.WaitForMusic, null),
            (KeyActions.LedMedium, "vorlage:gewinnspiel"),
            (KeyActions.MusicPlay, "m-gewinn"),
            (KeyActions.WaitForMusic, null),
            (KeyActions.MusicPlay, "m-break"),
            (KeyActions.LedLoop, "schleife:fp-screen,ochsner,kempa,update,partner-block"),
        ], StepsOf(board, DeckPlanButtons.BreakWithRaffle.Id));
        Assert.DoesNotContain(board.Button(DeckPlanButtons.BreakWithRaffle.Id)!.Action.Sequence, step => step.Action == KeyActions.Wait);
    }

    // Eine Folge nennt drei verschiedene Stücke. Keines davon darf durch die eigene Musik der
    // Taste ersetzt werden, sonst läuft dreimal dieselbe Durchsage.
    [Fact]
    public void A_run_keeps_every_track_it_names()
    {
        var board = Planned();

        var gespielt = board.Button(DeckPlanButtons.BreakWithRaffle.Id)!.Action.Sequence
            .Where(step => step.Action == KeyActions.MusicPlay)
            .Select(step => step.Target)
            .ToList();

        Assert.Equal(["m-lidl-break", "m-gastro", "m-gewinn", "m-break"], gespielt);
        Assert.Equal(gespielt.Count, gespielt.Distinct().Count());
    }

    // Dasselbe nach einem zweiten Lauf: die Belegung liest ihre eigene Arbeit und darf sie
    // nicht gegen das erste Stück der Taste eintauschen.
    [Fact]
    public void A_second_run_over_the_same_board_changes_nothing()
    {
        var once = Planned();
        var twice = DeckPlanTopUp.Fill(once, Full(), Music)!;

        foreach (var id in new[] { DeckPlanButtons.BreakWithRaffle.Id, DeckPlanButtons.BreakTwoFirst.Id, DeckPlanButtons.Warmup.Id })
            Assert.Equal(StepsOf(once, id), StepsOf(twice, id));
    }

    // Eine Pausentaste für alle Ligen: das Gewinnspiel steckt nur in der Fassung der obersten.
    [Fact]
    public void The_break_plays_the_raffle_in_the_top_league_only()
    {
        var key = Planned().Button(DeckPlanButtons.BreakWithRaffle.Id)!;

        Assert.Contains((KeyActions.LedMedium, "vorlage:gewinnspiel"),
            key.Action.Sequence.Select(step => (step.Action, step.Target)));
        Assert.DoesNotContain((KeyActions.LedMedium, "vorlage:gewinnspiel"),
            key.PerLeague![TabBoardStart.U17].Sequence.Select(step => (step.Action, step.Target)));
    }

    // Die zweite Pause ist geteilt: ihr erster Teil endet beim Grundbild, die Schlaufe gehört
    // dem zweiten.
    [Fact]
    public void The_first_part_of_the_second_break_ends_at_the_home_picture()
    {
        Assert.Equal(KeyActions.LedStop, StepsOf(Planned(), DeckPlanButtons.BreakTwoFirst.Id)[^1].Action);
        Assert.Equal(KeyActions.LedLoop, StepsOf(Planned(), DeckPlanButtons.BreakTwoSecond.Id)[^1].Action);
    }

    [Fact]
    public void The_entrance_music_carries_make_some_noise_in_every_league()
    {
        var button = Planned().Button(DeckPlanButtons.Entrance.Id)!;

        Assert.Equal(KeyActions.LedMedium, button.Action.Sequence[0].Action);
        Assert.Equal("vorlage:noise", button.Action.Sequence[0].Target);
        foreach (var (_, variant) in button.PerLeague!)
        {
            Assert.Equal("vorlage:noise", variant.Sequence[0].Target);
            Assert.NotEqual(button.Action.Sequence[1].Target, variant.Sequence[1].Target);
        }
    }

    [Fact]
    public void A_sequence_that_shows_something_sends_the_wall_home_when_it_is_done()
    {
        var board = Planned();

        foreach (var id in new[] { DeckPlanButtons.Gastro.Id, DeckPlanButtons.Raffle.Id, DeckPlanButtons.LidlEnd.Id })
            Assert.Equal(KeyActions.LedStop, StepsOf(board, id)[^1].Action);
    }

    [Fact]
    public void The_moment_keys_play_their_music_and_leave_the_wall_to_the_animation()
    {
        var board = Planned();
        var goal = board.Buttons.Single(b => b.Action.Special == SpecialKey.GoalHome);

        Assert.Equal("Tor RA", goal.Label);
        Assert.Equal(KeyActions.MusicPlay, Assert.Single(goal.Action.Sequence).Action);
    }

    // Mobiliar läuft auf zwei Flächen: der Screen hält das Standbild, die Bande spielt den
    // Clip, den das Backoffice dazu gestellt hat. Solange das Standbild fehlt, bleibt der Clip
    // auf dem Screen, damit die Belegung auch ohne das neue Medium vollständig bleibt.
    [Fact]
    public void Mobiliar_holds_its_still_picture_on_the_screen_once_it_is_in_the_library()
    {
        var mitBild = DeckPlanTopUp.Fill(Shipped(),
            DeckPlanBoard.Library([.. DeckPlanMedia.All, DeckPlanMedia.Partners, DeckPlanMedia.MobiliarStill]), Music)!;

        Assert.Contains((KeyActions.LedMedium, "medium:mobiliar-standbild"), StepsOf(mitBild, DeckPlanButtons.Mobiliar.Id));
        Assert.Contains((KeyActions.LedMedium, "medium:mobiliar"), StepsOf(Planned(), DeckPlanButtons.Mobiliar.Id));
    }

    // LIDL Pause teilt sich wie Mobiliar: der Jingle, das Standbild auf dem Screen, der Clip
    // auf der Bande. Die Pausenabläufe nehmen von dieser Taste weiterhin nur ihr Stück.
    [Fact]
    public void The_lidl_break_key_plays_its_jingle_and_holds_the_still_picture()
    {
        var mitBild = DeckPlanTopUp.Fill(Shipped(),
            DeckPlanBoard.Library([.. DeckPlanMedia.All, DeckPlanMedia.Partners, DeckPlanMedia.LidlStill]), Music)!;

        Assert.Equal(
        [
            (KeyActions.MusicPlay, "m-lidl-break"),
            (KeyActions.LedMedium, "medium:lidl-standbild"),
            (KeyActions.WaitForContent, null),
            (KeyActions.LedStop, null),
        ], StepsOf(mitBild, DeckPlanButtons.LidlBreak.Id));
        Assert.Equal(
        [
            (KeyActions.MusicPlay, "m-lidl-break"),
            (KeyActions.LedMedium, "medium:lidl-standbild"),
            (KeyActions.WaitForMusic, null),
        ], StepsOf(mitBild, DeckPlanButtons.BreakWithRaffle.Id).Take(3));
    }

    // Vor und nach dem Spiel laufen die Filme von LIDL, in der Pause steht das Standbild:
    // der Einlauf gehört zum Anfang, der Abspann zum Schluss, und dazwischen soll die Wand
    // nicht dasselbe zweimal zeigen.
    [Fact]
    public void Lidl_keeps_its_films_before_and_after_the_game()
    {
        var mitBild = DeckPlanTopUp.Fill(Shipped(),
            DeckPlanBoard.Library([.. DeckPlanMedia.All, DeckPlanMedia.Partners, DeckPlanMedia.LidlStill]), Music)!;

        Assert.Contains((KeyActions.LedMedium, "medium:lidl-anfang"), StepsOf(mitBild, DeckPlanButtons.LidlWelcome.Id));
        Assert.Contains((KeyActions.LedMedium, "medium:lidl"), StepsOf(mitBild, DeckPlanButtons.LidlEnd.Id));
    }

    // Die Pausenschlaufe endet beim Partner-Block, und der Block ersetzt den langen
    // ELPAG-Clip. Fehlt er in der Mediathek, läuft der alte Clip weiter: eine Schlaufe ohne
    // letzten Platz wäre schlechter als eine mit dem alten Film.
    [Fact]
    public void The_break_loop_ends_with_the_partner_block()
    {
        Assert.Contains((KeyActions.LedLoop, "schleife:fp-screen,ochsner,kempa,update,partner-block"),
            StepsOf(Planned(), DeckPlanButtons.BreakTwoSecond.Id));

        var ohneBlock = DeckPlanTopUp.Fill(Shipped(),
            DeckPlanBoard.Library([.. DeckPlanMedia.All, DeckPlanMedia.Elpag]), Music)!;

        Assert.Contains((KeyActions.LedLoop, "schleife:fp-screen,ochsner,kempa,update,elpag"),
            StepsOf(ohneBlock, DeckPlanButtons.BreakTwoSecond.Id));
    }

    // Timeout geht an beide Flächen: an vMix, weil der Livestream die Seite nennen muss, und an
    // die Wand, mit der Vorlage der Seite. Zwei Tasten, zwei Vorlagen: im Saal soll man nicht
    // raten müssen, wessen Auszeit läuft.
    [Fact]
    public void A_timeout_names_its_side_in_the_livestream_and_on_the_wall()
    {
        var board = Planned();

        foreach (var home in new[] { true, false })
        {
            var steps = StepsOf(board, TabBoardPhases.Timeout(home));
            var title = board.Button(TabBoardPhases.Timeout(home))!.Action.Sequence
                .Single(step => step.Action == KeyActions.VmixShow);

            Assert.Equal("title:timeout", title.Target);
            Assert.Equal(home ? "home" : "away", title.Side);
            Assert.Equal((KeyActions.LedMedium, home ? "vorlage:timeout-heim" : "vorlage:timeout-gast"), steps[^1]);
        }
    }

    // Jede Werbung bringt ihr eigenes Stück mit. Die Taste trägt die Durchsage als erstes
    // Stück, und wer die Gastro-Tafel damit füllte, liesse die Durchsage zweimal laufen.
    [Fact]
    public void The_second_break_plays_the_gastro_track_over_the_gastro_board()
    {
        Assert.Equal(
        [
            (KeyActions.MusicPlay, "m-lidl-break"),
            (KeyActions.LedMedium, "medium:lidl"),
            (KeyActions.WaitForMusic, null),
            (KeyActions.LedMedium, "vorlage:gastro"),
            (KeyActions.MusicPlay, "m-gastro"),
            (KeyActions.WaitForMusic, null),
            (KeyActions.LedMedium, "vorlage:gewinnspiel"),
            (KeyActions.MusicPlay, "m-gewinn"),
            (KeyActions.WaitForMusic, null),
            (KeyActions.LedStop, null),
        ], StepsOf(Planned(), DeckPlanButtons.BreakTwoFirst.Id));
    }

    // Das Gewinnspiel ist eine Animation wie die anderen und kein Film mehr: sie steht, solange
    // die Ansage läuft, und wartet darum auf das Stück und nicht auf eine Laufzeit.
    [Fact]
    public void The_raffle_shows_its_animation_and_waits_for_the_announcement()
    {
        Assert.Equal(
        [
            (KeyActions.LedMedium, "vorlage:gewinnspiel"),
            (KeyActions.MusicPlay, "m-gewinn"),
            (KeyActions.WaitForMusic, null),
            (KeyActions.LedStop, null),
        ], StepsOf(Planned(), DeckPlanButtons.Raffle.Id));
    }

    [Fact]
    public void Empty_net_reaches_the_livestream_with_its_own_title()
    {
        var board = Planned();

        foreach (var home in new[] { true, false })
        {
            var step = Assert.Single(board.Button(TabBoardPhases.EmptyNet(home))!.Action.Sequence);
            Assert.Equal(KeyActions.VmixShow, step.Action);
            Assert.Equal("title:emptynet", step.Target);
            Assert.Equal(home ? "home" : "away", step.Side);
        }
    }

    [Fact]
    public void The_sound_deck_keeps_only_what_can_be_heard()
    {
        var board = DeckPlanTopUp.Fill(TabBoardUpgrades.Apply(Shipped(), null).Board, Full(), Music)!;
        var sound = board.Deck(TabBoardUpgrades.SoundDeckId);
        if (sound is null) return;

        foreach (var layout in board.Layouts.Where(l => l.DeckId == sound.Id))
            foreach (var id in layout.Layout.ButtonIds)
                Assert.True(BoardFunctions.SoundOnly.Runs(board.Button(id)!.Action), id);
    }
}
