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
    ], new Dictionary<string, Hall>());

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
        var mk2 = start.Deck(TabBoardStart.Mk2Deck)! with { Own = new BoardLayout(Keys: [new Placement(4, SpecialKey.MusicStop)]) };
        var before = start with { Decks = start.Decks.Select(d => d.Id == mk2.Id ? mk2 : d).ToList() };

        var board = TabBoardUpgrades.MusicOnSmallDeck(before);

        Assert.Equal(mk2.Own, board.Deck(TabBoardStart.Mk2Deck)!.Own);
        Assert.Equal(before.Deck(TabBoardStart.XlDeck)!.Fixed, board.Deck(TabBoardStart.XlDeck)!.Fixed);
    }

    [Fact]
    public void Resetting_the_led_needs_the_led_wall_and_resetting_vmix_the_livestream()
    {
        Assert.Equal([BoardFunctions.LedId], BoardFunctions.Uses(new ButtonAction(KeyKinds.Special, Special: SpecialKey.LedReset)));
        Assert.Equal([BoardFunctions.LivestreamId], BoardFunctions.Uses(new ButtonAction(KeyKinds.Special, Special: SpecialKey.VmixReset)));
    }
}
