using RedAnts.Show.Domain;

namespace RedAnts.Show.Features.TabBoards.Admin;

public static class LayoutSlots
{
    public static IReadOnlyList<LayoutSlot> Of(TabBoard board, BoardDeck deck, BoardLayout layout, BoardLayout? behind = null)
    {
        var slots = new List<LayoutSlot>();
        for (var number = 1; number <= deck.Count; number++)
            slots.Add(SlotOf(board, deck, layout, behind, number));
        return slots;
    }

    public static IReadOnlyList<LayoutSlot> Preview(TabBoard board, BoardDeck deck, string tab, string league)
    {
        var keys = board.Resolve(deck, tab, league).ToDictionary(k => k.Number);
        var slots = new List<LayoutSlot>();
        for (var number = 1; number <= deck.Count; number++)
        {
            if (deck.Reserved(number))
                slots.Add(Reserved(deck, number));
            else if (keys.TryGetValue(number, out var key))
                slots.Add(new LayoutSlot(number, key.Position is null ? LayoutSlotKind.Placed : LayoutSlotKind.Run,
                    key.Button, Position: key.Position));
            else
                slots.Add(new LayoutSlot(number, LayoutSlotKind.Free));
        }
        return slots;
    }

    private static LayoutSlot SlotOf(TabBoard board, BoardDeck deck, BoardLayout layout, BoardLayout? behind, int number)
    {
        if (deck.Reserved(number))
            return Reserved(deck, number);
        if (Occupied(board, layout, number, LayoutSlotKind.Placed, LayoutSlotKind.Run) is { } own)
            return own;
        if (behind is not null && Occupied(board, behind, number, LayoutSlotKind.Always, LayoutSlotKind.Always) is { } always)
            return always;
        return new LayoutSlot(number, LayoutSlotKind.Free);
    }

    private static LayoutSlot Reserved(BoardDeck deck, int number) =>
        new(number, LayoutSlotKind.Reserved, Caption: number == deck.Panic ? "PANIC" : "Zurück");

    private static LayoutSlot? Occupied(TabBoard board, BoardLayout layout, int number, LayoutSlotKind placed, LayoutSlotKind inRun)
    {
        if (layout.PlacementAt(number) is { } placement)
            return new LayoutSlot(number, placed, board.Button(placement.Button), Missing(board, placement.Button));
        if (layout.RunAt(number) is not { } run)
            return null;
        if (run.Buttons.Count == 0)
            return new LayoutSlot(number, inRun, Caption: $"{run.Name} (leer)", RunId: run.Id);
        var index = number - run.Start;
        var id = run.Buttons[index];
        return new LayoutSlot(number, inRun, board.Button(id), Missing(board, id), index + 1, run.Id);
    }

    private static string? Missing(TabBoard board, string id) =>
        board.Button(id) is null ? $"fehlt: {id}" : null;
}
