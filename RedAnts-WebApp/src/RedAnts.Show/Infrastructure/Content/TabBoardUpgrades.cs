using RedAnts.Show.Domain;

namespace RedAnts.Show.Infrastructure.Content;

// One-time changes to a tab board that already lives in the database. Each runs once,
// remembered under its own settings key, so later edits in the admin stay untouched.
public static class TabBoardUpgrades
{
    public const string MusicDeckKey = "Show:TabBoard:Upgrade:MusicDeck";
    public const string LedPlayerKeysKey = "Show:TabBoard:Upgrade:BigSaveSquad";
    public const string NoiseKeyKey = "Show:TabBoard:Upgrade:MakeSomeNoise";

    // Buttons for «Big Save» and «Kadervorstellung», ready in the admin; placing them on a deck is left to the user.
    public static TabBoard LedPlayerButtons(TabBoard board)
    {
        var buttons = board.Buttons.ToList();
        foreach (var (special, label, category) in new[]
                 {
                     (SpecialKey.BigSaveHome, "Big Save Red Ants", TabBoardStart.Categories.Players),
                     (SpecialKey.SquadIntroHome, "Kadervorstellung Red Ants", TabBoardStart.Categories.Players),
                     (SpecialKey.MakeSomeNoise, "Make Some Noise", TabBoardStart.Categories.Led),
                 })
        {
            if (buttons.Any(b => b.Action.Kind == KeyKinds.Special && b.Action.Special == special)) continue;
            var key = SpecialKey.Of(special)!;
            buttons.Add(new BoardButton(ButtonIds.Next(label, buttons.Select(b => b.Id)), label, "#7a0b0f",
                new ButtonAction(KeyKinds.Special, Special: special, Livestream: false),
                key.Icon is { Length: > 0 } icon ? icon : null, Category: category));
        }
        return board with { Buttons = buttons };
    }

    private static readonly string[] Transport =
        [SpecialKey.MusicPrevious, SpecialKey.MusicPause, SpecialKey.MusicNext, SpecialKey.MusicStop, SpecialKey.MusicFade];

    private static readonly string[] Resets = [SpecialKey.LedReset, SpecialKey.VmixReset];

    private const string LedColor = "#1e5aa8";
    private const string VmixColor = "#7a3eb1";

    // The music controls move from the big deck's fixed row to the small deck's own page,
    // followed by single keys that reset the LED wall and vMix (everything but the clock).
    public static TabBoard MusicOnSmallDeck(TabBoard board)
    {
        var buttons = board.Buttons.ToList();
        var ids = Transport.Concat(Resets).Select(special => ButtonFor(special, buttons)).ToList();
        board = board with { Buttons = buttons };

        if (board.Decks.FirstOrDefault(d => !d.FollowsTab) is not { } small) return board;
        if ((small.Own ?? BoardLayout.Empty).ButtonIds.Any()) return board;

        var free = Enumerable.Range(1, small.Count).Where(n => !small.Reserved(n)).ToList();
        var placed = ids.Zip(free, (id, number) => new Placement(number, id)).ToList();
        var moved = placed.Select(p => p.Button).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var decks = board.Decks.Select(deck =>
        {
            if (deck == small) return deck with { Own = new BoardLayout(Keys: placed) };
            if (deck.Fixed is not { } layer) return deck;
            var kept = layer.Placements.Where(p => !moved.Contains(p.Button)).ToList();
            var rest = new BoardLayout(Keys: kept, Runs: layer.Runs);
            return deck with { Fixed = rest.ButtonIds.Any() ? rest : null };
        }).ToList();
        return board with { Decks = decks };
    }

    private static string ButtonFor(string special, List<BoardButton> buttons)
    {
        if (buttons.FirstOrDefault(b => b.Action.Kind == KeyKinds.Special && b.Action.Special == special) is { } existing)
            return existing.Id;
        var key = SpecialKey.Of(special)!;
        var id = ButtonIds.Next(special, buttons.Select(b => b.Id));
        var color = special switch
        {
            SpecialKey.LedReset => LedColor,
            SpecialKey.VmixReset => VmixColor,
            _ => DeckKey.DefaultColor,
        };
        var category = Resets.Contains(special) ? TabBoardStart.Categories.Functions : TabBoardStart.Categories.MusicControl;
        buttons.Add(new BoardButton(id, key.Label, color, new ButtonAction(KeyKinds.Special, Special: special),
            key.Icon is { Length: > 0 } icon ? icon : null, Category: category));
        return id;
    }
}
