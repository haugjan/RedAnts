using System.Text.Json;
using RedAnts.Show.Domain;
using RedAnts.Show.Infrastructure.Content;
using Xunit;

namespace RedAnts.Show.Tests.TabBoards;

public class TabBoardUpgradesTests
{
    private static TabBoard Start() => TabBoardStart.Build(
    [
        new Deck("xl", "Streamdeck XL", 8, 4, [new DeckPage(DeckPage.HomeId, "Start", null, [])], PanicKey: 25, BackKey: 17),
        new Deck("mk2", "Streamdeck Mk2", 5, 3, [new DeckPage(DeckPage.HomeId, "Start", null, [])], PanicKey: 15, BackKey: 11),
    ]);

    private static string? SpecialAt(TabBoard board, string deck, int number) =>
        board.Resolve(board.Deck(deck)!, BoardTabs.During, TabBoardStart.Lupl).FirstOrDefault(k => k.Number == number)?.Action.Special;

    [Fact]
    public void The_small_deck_gets_the_music_controls_and_the_two_resets()
    {
        var board = TabBoardUpgrades.MusicOnSmallDeck(Start()).Validated();

        Assert.Equal(
            [SpecialKey.MusicPrevious, SpecialKey.MusicPause, SpecialKey.MusicNext, SpecialKey.MusicStop, SpecialKey.MusicFade,
             SpecialKey.LedReset, SpecialKey.VmixReset],
            Enumerable.Range(1, 7).Select(n => SpecialAt(board, TabBoardStart.Mk2Deck, n)));
    }

    [Fact]
    public void The_big_deck_frees_its_fixed_music_row()
    {
        var before = Start();
        Assert.NotNull(before.Deck(TabBoardStart.XlDeck)!.Fixed);

        var board = TabBoardUpgrades.MusicOnSmallDeck(before);

        Assert.Null(board.Deck(TabBoardStart.XlDeck)!.Fixed);
    }

    [Fact]
    public void Existing_buttons_are_reused_and_missing_ones_added_once()
    {
        var before = Start();

        var board = TabBoardUpgrades.MusicOnSmallDeck(before);

        Assert.Equal(before.Buttons.Count + 3, board.Buttons.Count);
        Assert.Single(board.Buttons, b => b.Action.Special == SpecialKey.MusicPrevious);
        Assert.Single(board.Buttons, b => b.Action.Special == SpecialKey.LedReset);
    }

    [Fact]
    public void A_small_deck_that_is_already_set_up_stays_as_it_is()
    {
        var start = Start();
        var mk2 = start.Deck(TabBoardStart.Mk2Deck)!;
        var mine = new TabLayout(mk2.Id, BoardTabs.Before, new BoardLayout(Keys: [new Placement(4, "logo")]));
        var before = start with { Layouts = [.. start.Layouts, mine] };

        var board = TabBoardUpgrades.MusicOnSmallDeck(before);

        Assert.Equal([mine], board.Layouts.Where(l => l.DeckId == mk2.Id));
        Assert.Equal(before.Deck(TabBoardStart.XlDeck)!.Fixed, board.Deck(TabBoardStart.XlDeck)!.Fixed);
    }

    [Fact]
    public void The_sound_deck_copies_the_tabs_of_the_xl_and_keeps_only_what_makes_a_sound()
    {
        var before = Start();
        var xl = before.Deck(TabBoardStart.XlDeck)!;
        var silent = new BoardButton("vmix-titel", "Titel", "#111111",
            new ButtonAction(KeyKinds.Steps, Steps: [new KeyStep(KeyActions.VmixShow, "title:coach")]));
        var loud = before.Buttons.First(b => BoardFunctions.SoundOnly.Runs(b.Action));
        var layout = new BoardLayout(Keys: [new Placement(1, silent.Id), new Placement(2, loud.Id)]);
        var board = TabBoardUpgrades.SoundDeck(before with
        {
            Buttons = [.. before.Buttons, silent],
            Layouts = [new TabLayout(xl.Id, BoardTabs.Before, layout)],
        }).Validated();

        var deck = board.Deck(TabBoardUpgrades.SoundDeckId)!;
        Assert.Equal((xl.Columns, xl.Rows, xl.Panic, xl.Back), (deck.Columns, deck.Rows, deck.Panic, deck.Back));
        Assert.Equal([new Placement(2, loud.Id)], board.LayoutFor(deck.Id, BoardTabs.Before).Placements);
    }

    [Fact]
    public void The_sound_deck_is_added_once()
    {
        var board = TabBoardUpgrades.SoundDeck(Start());

        Assert.Equal(board.Decks, TabBoardUpgrades.SoundDeck(board).Decks);
    }

    [Fact]
    public void Make_some_noise_becomes_a_button_that_shows_the_led_medium_and_keeps_its_place()
    {
        var start = Start();
        var former = new BoardButton("make-some-noise", "Make Some Noise", "#7a0b0f",
            new ButtonAction(KeyKinds.Special, Special: "make-some-noise", Livestream: false,
                Steps: [new KeyStep(KeyActions.MusicPlay, "einlauf")]), Icon: "📣");
        var before = start with { Buttons = [.. start.Buttons, former] };

        var board = TabBoardUpgrades.NoiseAsMedium(before).Validated();

        var noise = board.Button("make-some-noise")!;
        Assert.Equal(KeyKinds.Steps, noise.Action.Kind);
        Assert.Equal([KeyActions.LedMedium, KeyActions.MusicPlay], noise.Action.Sequence.Select(s => s.Action));
        Assert.Equal(KeyActions.MediumPrefix + TabBoardUpgrades.NoiseMedium, noise.Action.Sequence[0].Target);
        Assert.Equal(before.Buttons.Count, board.Buttons.Count);
    }

    [Fact]
    public void Without_a_former_button_make_some_noise_is_added_once()
    {
        var once = TabBoardUpgrades.NoiseAsMedium(Start());
        var twice = TabBoardUpgrades.NoiseAsMedium(once);

        Assert.Equal(Start().Buttons.Count + 1, once.Buttons.Count);
        Assert.Equal(once.Buttons.Count, twice.Buttons.Count);
    }

    [Fact]
    public void A_board_behind_the_latest_revision_gets_the_missing_upgrades_in_order()
    {
        var (board, applied) = TabBoardUpgrades.Apply(Start() with { Revision = 1 }, null);

        Assert.Equal(TabBoardUpgrades.All.Skip(1).Select(u => u.Name), applied.Select(u => u.Name));
        Assert.Equal(TabBoardUpgrades.Latest, board.Revision);
        Assert.NotNull(board.Deck(TabBoardUpgrades.SoundDeckId));
        Assert.Single(board.Buttons, b => b.Action.Special == SpecialKey.SquadIntroAway);
    }

    [Fact]
    public void A_board_at_the_latest_revision_is_left_alone()
    {
        var current = Start() with { Revision = TabBoardUpgrades.Latest };

        var (board, applied) = TabBoardUpgrades.Apply(current, null);

        Assert.Empty(applied);
        Assert.Same(current, board);
    }

    [Fact]
    public void A_fresh_board_starts_at_the_latest_revision()
    {
        var (board, _) = TabBoardUpgrades.Apply(Start(), null);

        Assert.Equal(TabBoardUpgrades.Latest, board.Revision);
        Assert.Equal(TabBoardUpgrades.All.Select(u => u.Name), TabBoardUpgrades.Apply(Start(), null).Applied.Select(u => u.Name));
    }

    [Fact]
    public void A_board_from_before_the_revision_counts_its_former_markers_in_order()
    {
        var first = TabBoardUpgrades.All.Take(3).Select(u => u.FormerKey).ToHashSet();
        var gap = new HashSet<string> { TabBoardUpgrades.All[0].FormerKey, TabBoardUpgrades.All[2].FormerKey };

        Assert.Equal(3, TabBoardUpgrades.RevisionFromMarkers(first));
        Assert.Equal(1, TabBoardUpgrades.RevisionFromMarkers(gap));
        Assert.Equal(0, TabBoardUpgrades.RevisionFromMarkers(new HashSet<string>()));
    }

    [Fact]
    public void The_revision_is_stored_with_the_board_and_the_version_is_not()
    {
        var json = JsonSerializer.Serialize(Start() with { Revision = 4, Version = 9 }, ShowJson.Options);

        var back = JsonSerializer.Deserialize<TabBoard>(json, ShowJson.Options)!;

        Assert.Equal(4, back.Revision);
        Assert.Equal(0, back.Version);
        Assert.DoesNotContain("\"version\"", json);
    }

    [Fact]
    public void The_medium_id_of_make_some_noise_follows_its_name() =>
        Assert.Equal(TabBoardUpgrades.NoiseMedium, LedMediaLibrary.Empty.NewId("Make Some Noise"));

    [Fact]
    public void The_second_break_starts_with_the_keys_of_the_first_one()
    {
        var start = Start();
        var xl = start.Deck(TabBoardStart.XlDeck)!;
        var any = start.Buttons[0].Id;
        var first = new TabLayout(xl.Id, BoardTabs.Break, new BoardLayout(Keys: [new Placement(3, any)]));
        var before = start with { Layouts = [.. start.Layouts.Where(l => l.Tab != BoardTabs.SecondBreak), first] };

        var board = TabBoardUpgrades.SecondBreak(before).Validated();

        Assert.Equal(
            board.LayoutFor(xl.Id, BoardTabs.Break).Placements,
            board.LayoutFor(xl.Id, BoardTabs.SecondBreak).Placements);
    }

    [Fact]
    public void A_second_break_that_is_already_set_up_stays_as_it_is()
    {
        var start = Start();
        var xl = start.Deck(TabBoardStart.XlDeck)!;
        var any = start.Buttons[0].Id;
        var mine = new TabLayout(xl.Id, BoardTabs.SecondBreak, new BoardLayout(Keys: [new Placement(7, any)]));
        var before = start with { Layouts = [.. start.Layouts.Where(l => l.Tab != BoardTabs.SecondBreak), mine] };

        var board = TabBoardUpgrades.SecondBreak(before);

        Assert.Equal([new Placement(7, any)], board.LayoutFor(xl.Id, BoardTabs.SecondBreak).Placements);
        Assert.Single(board.Layouts, l => l.DeckId == xl.Id && l.Tab == BoardTabs.SecondBreak);
    }

    [Fact]
    public void Resetting_the_led_needs_the_led_wall_and_resetting_vmix_the_livestream()
    {
        Assert.Equal([BoardFunctions.LedId], BoardFunctions.Uses(new ButtonAction(KeyKinds.Special, Special: SpecialKey.LedReset)));
        Assert.Equal([BoardFunctions.LivestreamId], BoardFunctions.Uses(new ButtonAction(KeyKinds.Special, Special: SpecialKey.VmixReset)));
    }
}
