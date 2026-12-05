using System.Text.Json;
using RedAnts.Show.Domain;
using RedAnts.Show.Infrastructure.Content;
using Xunit;

namespace RedAnts.Show.Tests.TabBoards;

public class TabBoardPerDeckLayoutsTests
{
    private const string FormerBoard = """
    {
      "leagues": [{ "id": "lupl", "name": "L-UPL" }],
      "buttons": [{ "id": "logo", "label": "Logo", "color": "#111111", "action": { "kind": "musik", "musicId": "logo" } }],
      "layouts": [
        { "tab": "vor-spiel", "columns": 8, "rows": 4, "layout": { "keys": [{ "number": 1, "button": "logo" }] } },
        { "tab": "pause", "columns": 8, "rows": 4, "layout": { "keys": [{ "number": 2, "button": "logo" }] } }
      ],
      "decks": [
        { "id": "tabs-xl", "name": "XL", "columns": 8, "rows": 4, "followsTab": true, "panicKey": 25, "backKey": 17 },
        { "id": "tabs-mk2", "name": "Mk2", "columns": 5, "rows": 3, "followsTab": false, "panicKey": 15, "backKey": 11,
          "own": { "keys": [{ "number": 3, "button": "logo" }] } }
      ]
    }
    """;

    private static TabBoard Read() =>
        JsonSerializer.Deserialize<TabBoard>(FormerBoard, ShowJson.Options)!;

    [Fact]
    public void A_deck_that_followed_the_tab_keeps_the_layout_of_its_size()
    {
        var board = TabBoardPerDeckLayouts.From(Read(), FormerBoard).Validated();

        Assert.Equal([new Placement(1, "logo")], board.LayoutFor("tabs-xl", BoardTabs.Before).Placements);
        Assert.Equal([new Placement(2, "logo")], board.LayoutFor("tabs-xl", BoardTabs.Break).Placements);
    }

    [Fact]
    public void A_deck_with_its_own_page_shows_it_on_every_tab()
    {
        var board = TabBoardPerDeckLayouts.From(Read(), FormerBoard).Validated();

        Assert.All(BoardTabs.All, tab =>
            Assert.Equal([new Placement(3, "logo")], board.LayoutFor("tabs-mk2", tab.Id).Placements));
    }

    [Fact]
    public void A_board_without_the_former_shape_is_left_alone()
    {
        var board = Read() with { Layouts = [new TabLayout("tabs-xl", BoardTabs.Before, BoardLayout.Empty)] };

        Assert.Equal(board.Layouts, TabBoardPerDeckLayouts.From(board, null).Layouts);
    }
}
