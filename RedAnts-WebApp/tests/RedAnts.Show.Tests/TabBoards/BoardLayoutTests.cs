using RedAnts.Show.Features.TabBoards.Admin;
using RedAnts.Domain;
using RedAnts.Show.Domain;
using Xunit;

namespace RedAnts.Show.Tests.TabBoards;

public class BoardLayoutTests
{
    private const string Lupl = "lupl";
    private const string U21 = "u21";

    private static readonly BoardDeck Xl = new("xl", "XL", 8, 4, PanicKey: 32, BackKey: 25);

    private static readonly BoardDeck Mk2 = new("mk2", "Mk2", 5, 3, PanicKey: 15, BackKey: 11);

    private static BoardButton Music(string id, params string[] leagues) =>
        new(id, id, "#2b3038", new ButtonAction(KeyKinds.Music, MusicId: id), Leagues: leagues.Length > 0 ? leagues : null);

    private static TabBoard Board(BoardLayout layout, BoardDeck? deck = null) => new(
        [new League(Lupl, "L-UPL"), new League(U21, "U21")],
        [Music("mobiliar", Lupl), Music("wartesong"), Music("lidl", Lupl), Music("bully"), Music("logo"), Music("play")],
        [new TabLayout((deck ?? Xl).Id, BoardTabs.Before, layout)],
        [deck ?? Xl]);

    private static BoardLayout Entrance(int start) =>
        new(Runs: [new NumberedRun("einlaufen", "Einlaufen", start, ["mobiliar", "wartesong", "lidl", "bully"])]);

    [Fact]
    public void A_button_lands_on_a_free_slot()
    {
        var layout = BoardLayout.Empty.Place(Xl, 3, "logo");

        Assert.Equal(new Placement(3, "logo"), Assert.Single(layout.Placements));
    }

    [Fact]
    public void Placing_again_on_a_placed_slot_replaces_the_button()
    {
        var replaced = (BoardLayout.Empty.Place(Xl, 3, "logo")).Place(Xl, 3, "bully");

        Assert.Equal(new Placement(3, "bully"), Assert.Single(replaced.Placements));
    }

    [Theory]
    [InlineData(10)]
    [InlineData(25)]
    [InlineData(32)]
    [InlineData(33)]
    public void Nothing_lands_inside_a_run_on_panic_back_or_off_the_grid(int number)
    {
        Assert.Throws<ValidationException>(() => (Entrance(9)).Place(Xl, number, "logo"));
    }

    [Fact]
    public void The_layer_on_every_tab_blocks_its_slots_for_the_tab()
    {
        var always = new BoardLayout([new Placement(1, "play")]);

        Assert.Throws<ValidationException>(() => BoardLayout.Empty.Place(Xl, 1, "logo", always));
    }

    [Fact]
    public void A_run_grows_into_the_next_slot_and_stops_at_a_taken_one()
    {
        var layout = (Entrance(9)).Place(Xl, 14, "logo");

        var grown = layout.AddToRun(Xl, "einlaufen", "logo");

        Assert.Equal([9, 10, 11, 12, 13], grown.Run("einlaufen")!.Span);
        Assert.Throws<ValidationException>(() => grown.AddToRun(Xl, "einlaufen", "bully"));
    }

    [Fact]
    public void A_run_on_a_small_deck_carries_on_into_the_next_row()
    {
        var (layout, id) = BoardLayout.Empty.AddRun(Mk2, "Einlaufen", 4);
        foreach (var button in new[] { "mobiliar", "wartesong", "lidl" })
            layout = layout.AddToRun(Mk2, id, button);

        var slots = LayoutSlots.Of(Board(BoardLayout.Empty, Mk2), Mk2, layout);

        Assert.Equal([4, 5, 6], slots.Where(s => s.Kind == LayoutSlotKind.Run).Select(s => s.Number));
        Assert.Equal([1, 2, 3], slots.Where(s => s.Kind == LayoutSlotKind.Run).Select(s => s.Position!.Value));
    }

    [Fact]
    public void An_empty_run_holds_its_start_slot()
    {
        var (layout, id) = BoardLayout.Empty.AddRun(Xl, "Einlaufen", 9);

        Assert.False(layout.IsFree(Xl, 9));
        Assert.Equal(id, layout.RunAt(9)!.Id);
    }

    [Fact]
    public void A_run_needs_a_name_and_a_free_start()
    {
        Assert.Throws<ValidationException>(() => BoardLayout.Empty.AddRun(Xl, " ", 9));
        Assert.Throws<ValidationException>(() => (Entrance(9)).AddRun(Xl, "Zweite", 11));
    }

    [Fact]
    public void Shifting_swaps_neighbours_and_ignores_the_edges()
    {
        var layout = (Entrance(9)).Shift("einlaufen", 1, -1);
        var unchanged = layout.Shift("einlaufen", 0, -1);

        Assert.Equal(["wartesong", "mobiliar", "lidl", "bully"], unchanged.Run("einlaufen")!.Buttons);
    }

    [Fact]
    public void A_run_moves_only_onto_free_slots()
    {
        var layout = (Entrance(9)).Place(Xl, 20, "logo");

        Assert.Equal(10, (layout.MoveRun(Xl, "einlaufen", 10)).Run("einlaufen")!.Start);
        Assert.Throws<ValidationException>(() => layout.MoveRun(Xl, "einlaufen", 18));
        Assert.Throws<ValidationException>(() => layout.MoveRun(Xl, "einlaufen", 30));
    }

    [Fact]
    public void A_placement_moves_onto_a_free_slot_only()
    {
        var layout = (Entrance(9)).Place(Xl, 1, "logo");

        Assert.Equal(2, Assert.Single(layout.Move(Xl, 1, 2).Placements).Number);
        Assert.Throws<ValidationException>(() => layout.Move(Xl, 1, 9));
    }

    [Fact]
    public void The_preview_moves_the_run_up_in_a_league_with_fewer_buttons()
    {
        var board = Board(Entrance(9));

        var slots = LayoutSlots.Preview(board, Xl, BoardTabs.Before, U21);

        var run = slots.Where(s => s.Kind == LayoutSlotKind.Run).ToList();
        Assert.Equal([9, 10], run.Select(s => s.Number));
        Assert.Equal(["wartesong", "bully"], run.Select(s => s.Button!.Id));
        Assert.Equal([1, 2], run.Select(s => s.Position!.Value));
        Assert.Equal(LayoutSlotKind.Reserved, slots.Single(s => s.Number == 25).Kind);
    }

    [Fact]
    public void Edited_layouts_pass_the_board_validation()
    {
        var (layout, id) = (BoardLayout.Empty.Place(Xl, 1, "logo")).AddRun(Xl, "Einlaufen", 9);
        layout = layout.AddToRun(Xl, id, "mobiliar");
        layout = layout.AddToRun(Xl, id, "bully");

        Board(layout).Validated();
    }
}
