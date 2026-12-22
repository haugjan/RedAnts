using RedAnts.Show.Domain;

namespace RedAnts.Show.Infrastructure.Content;

public sealed record TabBoardUpgrade(string Name, string FormerKey, string Message, Func<TabBoard, string?, TabBoard> Apply);

public static class TabBoardUpgrades
{
    public const string SoundDeckId = "tabs-xl-sound";

    public const string NoiseMedium = "make-some-noise";

    private const string FormerNoiseSpecial = "make-some-noise";

    public static IReadOnlyList<TabBoardUpgrade> All { get; } =
    [
        new("per-deck-layouts", TabBoardPerDeckLayouts.Key, "jedes Deck hat jetzt seine eigene Belegung pro Tab", TabBoardPerDeckLayouts.From),
        new("music-deck", "Show:TabBoard:Upgrade:MusicDeck", "Musiksteuerung und Zurücksetzen liegen jetzt auf dem kleinen Deck", (board, _) => MusicOnSmallDeck(board)),
        new("led-player-keys", "Show:TabBoard:Upgrade:BigSaveSquad", "Buttons für Big Save und Kadervorstellung stehen bereit", (board, _) => LedPlayerButtons(board)),
        new("squad-away", "Show:TabBoard:Upgrade:SquadAway", "Button für die Kadervorstellung der Gäste steht bereit", (board, _) => LedPlayerButtons(board)),
        new("noise-medium", "Show:TabBoard:Upgrade:MakeSomeNoiseMedium", "Make Some Noise zeigt das LED-Medium gleichen Namens", (board, _) => NoiseAsMedium(board)),
        new("sound-deck", "Show:TabBoard:Upgrade:SoundDeck", "das Deck «Streamdeck XL nur Sound» steht bereit", (board, _) => SoundDeck(board)),
        new("second-break", "Show:TabBoard:Upgrade:SecondBreak", "die Pause ist in «1. Pause» und «2. Pause» geteilt", (board, _) => SecondBreak(board)),
    ];

    public static int Latest => All.Count;

    public static (TabBoard Board, IReadOnlyList<TabBoardUpgrade> Applied) Apply(TabBoard board, string? storedJson)
    {
        var applied = new List<TabBoardUpgrade>();
        for (var revision = Math.Max(0, board.Revision); revision < All.Count; revision++)
        {
            var upgrade = All[revision];
            board = upgrade.Apply(board, storedJson).Validated() with { Revision = revision + 1 };
            applied.Add(upgrade);
        }
        return (board, applied);
    }

    public static int RevisionFromMarkers(IReadOnlySet<string> presentKeys) =>
        All.TakeWhile(upgrade => presentKeys.Contains(upgrade.FormerKey)).Count();

    public static TabBoard LedPlayerButtons(TabBoard board)
    {
        var buttons = board.Buttons.ToList();
        foreach (var (special, label) in new[] { (SpecialKey.BigSaveHome, "Big Save Red Ants"), (SpecialKey.SquadIntroHome, "Kadervorstellung Red Ants"), (SpecialKey.SquadIntroAway, "Kadervorstellung Gast") })
        {
            if (buttons.Any(b => b.Action.Kind == KeyKinds.Special && b.Action.Special == special)) continue;
            var key = SpecialKey.Of(special)!;
            buttons.Add(new BoardButton(ButtonIds.Next(label, buttons.Select(b => b.Id)), label, "#7a0b0f",
                new ButtonAction(KeyKinds.Special, Special: special, Livestream: false),
                key.Icon is { Length: > 0 } icon ? icon : null, Category: TabBoardStart.Categories.Players));
        }
        return board with { Buttons = buttons };
    }

    public static TabBoard NoiseAsMedium(TabBoard board)
    {
        var steps = new List<KeyStep> { new(KeyActions.LedMedium, KeyActions.MediumPrefix + NoiseMedium) };
        var buttons = board.Buttons.Select(b => b.Action.Kind == KeyKinds.Special && b.Action.Special == FormerNoiseSpecial
            ? b with { Action = new ButtonAction(KeyKinds.Steps, Steps: steps.Concat(b.Action.Sequence).ToList()), Icon = null, Category = TabBoardStart.Categories.Led }
            : b).ToList();
        if (!buttons.Any(b => b.Action.Sequence.Any(s => s.Action == KeyActions.LedMedium && s.Target == KeyActions.MediumPrefix + NoiseMedium)))
            buttons.Add(new BoardButton(ButtonIds.Next("Make Some Noise", buttons.Select(b => b.Id)), "Make Some Noise", "#7a0b0f",
                new ButtonAction(KeyKinds.Steps, Steps: steps), Category: TabBoardStart.Categories.Led));
        return board with { Buttons = buttons };
    }

    public static TabBoard SoundDeck(TabBoard board)
    {
        if (board.Deck(SoundDeckId) is not null) return board;
        if (board.Deck(TabBoardStart.XlDeck) is not { } xl) return board;

        var deck = new BoardDeck(SoundDeckId, "Streamdeck XL nur Sound", xl.Columns, xl.Rows,
            Fixed: Audible(board, xl.Fixed), PanicKey: xl.PanicKey, BackKey: xl.BackKey);
        var layouts = board.Layouts
            .Where(l => string.Equals(l.DeckId, xl.Id, StringComparison.OrdinalIgnoreCase))
            .Select(l => new { l.Tab, Layout = Audible(board, l.Layout) })
            .Where(l => l.Layout is not null)
            .Select(l => new TabLayout(deck.Id, l.Tab, l.Layout!))
            .ToList();
        return board with { Decks = [.. board.Decks, deck], Layouts = [.. board.Layouts, .. layouts] };
    }

    public static TabBoard SecondBreak(TabBoard board)
    {
        var served = board.Layouts
            .Where(l => l.Tab == BoardTabs.SecondBreak)
            .Select(l => l.DeckId)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var copies = board.Layouts
            .Where(l => l.Tab == BoardTabs.Break && !served.Contains(l.DeckId))
            .Select(l => new TabLayout(l.DeckId, BoardTabs.SecondBreak, l.Layout))
            .ToList();
        return copies.Count == 0 ? board : board with { Layouts = [.. board.Layouts, .. copies] };
    }

    private static BoardLayout? Audible(TabBoard board, BoardLayout? layout)
    {
        if (layout is null) return null;
        bool Plays(string id) => board.Button(id) is { } button && BoardFunctions.SoundOnly.Runs(button.Action);
        var kept = new BoardLayout(
            Keys: layout.Placements.Where(p => Plays(p.Button)).ToList(),
            Runs: layout.Sequences
                .Select(run => run with { Buttons = run.Buttons.Where(Plays).ToList() })
                .Where(run => run.Buttons.Count > 0)
                .ToList());
        return kept.ButtonIds.Any() ? kept : null;
    }

    private static readonly string[] Transport =
        [SpecialKey.MusicPrevious, SpecialKey.MusicPause, SpecialKey.MusicNext, SpecialKey.MusicStop, SpecialKey.MusicFade];

    private static readonly string[] Resets = [SpecialKey.LedReset, SpecialKey.VmixReset];

    private const string LedColor = "#1e5aa8";
    private const string VmixColor = "#7a3eb1";

    public static TabBoard MusicOnSmallDeck(TabBoard board)
    {
        var buttons = board.Buttons.ToList();
        var ids = Transport.Concat(Resets).Select(special => ButtonFor(special, buttons)).ToList();
        board = board with { Buttons = buttons };

        if (board.Deck(TabBoardStart.Mk2Deck) is not { } small) return board;
        if (board.Layouts.Any(l => l.DeckId.Equals(small.Id, StringComparison.OrdinalIgnoreCase))) return board;

        var free = Enumerable.Range(1, small.Count).Where(n => !small.Reserved(n)).ToList();
        var placed = ids.Zip(free, (id, number) => new Placement(number, id)).ToList();
        var moved = placed.Select(p => p.Button).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var layout = new BoardLayout(Keys: placed);

        var decks = board.Decks.Select(deck =>
        {
            if (deck.Fixed is not { } layer) return deck;
            var kept = layer.Placements.Where(p => !moved.Contains(p.Button)).ToList();
            var rest = new BoardLayout(Keys: kept, Runs: layer.Runs);
            return deck with { Fixed = rest.ButtonIds.Any() ? rest : null };
        }).ToList();
        var layouts = board.Layouts.Concat(BoardTabs.All.Select(tab => new TabLayout(small.Id, tab.Id, layout))).ToList();
        return board with { Decks = decks, Layouts = layouts };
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
