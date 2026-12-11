namespace RedAnts.Show.Domain;

public static class BoardCompiler
{
    public static Deck Compile(this TabBoard board, BoardDeck deck, string tab, string league) =>
        new(
            deck.Id,
            deck.Name,
            deck.Columns,
            deck.Rows,
            [new DeckPage(DeckPage.HomeId, BoardTabs.Label(tab), null, board.Resolve(deck, tab, league)
                .Select(ToKey)
                .ToList())],
            deck.Panic,
            deck.Back);

    public static string LeagueOf(this TabBoard board, string? gameLeague) =>
        board.Leagues.FirstOrDefault(l => l.Name.Equals(gameLeague ?? "", StringComparison.OrdinalIgnoreCase)
                || l.Id.Equals(gameLeague ?? "", StringComparison.OrdinalIgnoreCase))?.Id
            ?? board.Leagues.FirstOrDefault()?.Id
            ?? "";

    public static bool Drives(this TabBoard board, BoardDeck deck, string tab) =>
        board.LayoutOf(deck, tab).ButtonIds.Any() || (deck.Fixed?.ButtonIds.Any() ?? false);

    public static Deck Waiting(BoardDeck deck) =>
        new(deck.Id, deck.Name, deck.Columns, deck.Rows, [Deck.Empty(DeckPage.HomeId, "Bord nicht gestartet")], deck.Panic, deck.Back);

    private static DeckKey ToKey(ResolvedKey key) => new(
        key.Number,
        key.Action.Kind,
        key.Position is { } position ? $"{position}. {key.Button.Label}" : key.Button.Label,
        key.Button.Color,
        key.Button.Icon,
        key.Action.MusicId,
        key.Action.Special,
        Live: key.Action.Live,
        Steps: key.Action.Steps,
        Livestream: key.Action.Livestream,
        Led: key.Action.Led);
}
