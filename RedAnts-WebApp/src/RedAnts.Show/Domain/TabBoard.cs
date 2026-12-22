using System.Text.Json.Serialization;
namespace RedAnts.Show.Domain;

public static class BoardTabs
{
    public const string Before = "vor-spiel";
    public const string During = "spiel";
    public const string Break = "pause";
    public const string SecondBreak = "pause-2";
    public const string After = "nach-spiel";
    public const string Other = "sonstiges";

    public static IReadOnlyList<(string Id, string Label)> All { get; } =
    [
        (Before, "Vor dem Spiel"),
        (During, "Während dem Spiel"),
        (Break, "1. Pause"),
        (SecondBreak, "2. Pause"),
        (After, "Nach dem Spiel"),
        (Other, "Sonstiges"),
    ];

    public static bool Known(string? id) => All.Any(tab => tab.Id == id);

    public static string Label(string id) => All.FirstOrDefault(tab => tab.Id == id).Label ?? id;
}

public sealed record League(string Id, string Name, bool Livestream = true, bool Players = true, string Screen = "")
{
    public string ScreenOrDefault => Screen is { Length: > 0 } chosen ? chosen : Hall.FallbackScreen;

    public League Validated()
    {
        ValidationException.ThrowIfBlank(Id, nameof(Id), "Liga: Kennung");
        ValidationException.ThrowIfBlank(Name, nameof(Name), "Liga: Name");
        return this;
    }
}

public sealed record ButtonAction(
    string Kind,
    string? MusicId = null,
    string? Special = null,
    string? Live = null,
    IReadOnlyList<KeyStep>? Steps = null,
    bool Livestream = true,
    bool Led = true)
{
    public static readonly IReadOnlyList<string> Kinds = [KeyKinds.Music, KeyKinds.Steps, KeyKinds.Special, KeyKinds.Live];

    public IReadOnlyList<KeyStep> Sequence => Steps ?? [];

    public ButtonAction Validated(string button)
    {
        if (!Kinds.Contains(Kind))
            throw new ValidationException(nameof(Kind), $"Button „{button}“: unbekannte Art „{Kind}“.");
        if (Kind == KeyKinds.Music && string.IsNullOrWhiteSpace(MusicId))
            throw new ValidationException(nameof(MusicId), $"Button „{button}“: bitte eine Musik wählen.");
        if (Kind == KeyKinds.Special && SpecialKey.Of(Special) is null)
            throw new ValidationException(nameof(Special), $"Button „{button}“: bitte eine feste Funktion wählen.");
        foreach (var step in Sequence) step.Validated();
        return this;
    }
}

public sealed record BoardButton(
    string Id,
    string Label,
    string Color,
    ButtonAction Action,
    string? Icon = null,
    IReadOnlyList<string>? Leagues = null,
    IReadOnlyDictionary<string, ButtonAction>? PerLeague = null,
    string? State = null,
    string? Category = null)
{
    public bool OfferedIn(string league) =>
        Leagues is not { Count: > 0 } only || only.Contains(league, StringComparer.OrdinalIgnoreCase);

    public ButtonAction ActionIn(string league) =>
        PerLeague is { Count: > 0 } variants
        && variants.FirstOrDefault(v => v.Key.Equals(league, StringComparison.OrdinalIgnoreCase)) is { Value: { } variant }
            ? variant
            : Action;

    public BoardButton OfferedEverywhere() => this with { Leagues = null };

    public BoardButton LimitedTo(IEnumerable<string> leagues) => this with { Leagues = leagues.ToList() };

    public BoardButton OfferIn(string league, bool on, IEnumerable<string> known)
    {
        var only = (Leagues ?? []).Where(l => !l.Equals(league, StringComparison.OrdinalIgnoreCase)).ToList();
        if (on) only.Add(league);
        return LimitedTo(known.Where(id => only.Contains(id, StringComparer.OrdinalIgnoreCase)));
    }

    public BoardButton VaryPerLeague(bool on) =>
        this with { PerLeague = on ? PerLeague ?? new Dictionary<string, ButtonAction>() : null };

    public BoardButton VaryIn(string league, ButtonAction? variant)
    {
        var variants = (PerLeague ?? new Dictionary<string, ButtonAction>())
            .Where(v => !v.Key.Equals(league, StringComparison.OrdinalIgnoreCase))
            .ToDictionary(v => v.Key, v => v.Value, StringComparer.OrdinalIgnoreCase);
        if (variant is not null) variants[league] = variant;
        return this with { PerLeague = variants };
    }

    public BoardButton Validated(IReadOnlySet<string> leagues)
    {
        ValidationException.ThrowIfBlank(Id, nameof(Id), "Button: Kennung");
        ValidationException.ThrowIfBlank(Label, nameof(Label), $"Button „{Id}“: Text");
        Action.Validated(Label);
        foreach (var league in Leagues ?? [])
            if (!leagues.Contains(league))
                throw new ValidationException(nameof(Leagues), $"Button „{Label}“: die Liga „{league}“ gibt es nicht.");
        foreach (var (league, variant) in PerLeague ?? new Dictionary<string, ButtonAction>())
        {
            if (!leagues.Contains(league))
                throw new ValidationException(nameof(PerLeague), $"Button „{Label}“: die Liga „{league}“ gibt es nicht.");
            variant.Validated(Label);
        }
        return this;
    }
}

public static class ButtonIds
{
    public static string Slug(string label)
    {
        var text = label.ToLowerInvariant().Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("ß", "ss");
        var slug = new System.Text.StringBuilder();
        foreach (var c in text)
        {
            if (char.IsAsciiLetterOrDigit(c)) slug.Append(c);
            else if (slug.Length > 0 && slug[^1] != '-') slug.Append('-');
        }
        var result = slug.ToString().Trim('-');
        return result.Length > 0 ? result : "button";
    }

    public static string Next(string label, IEnumerable<string> taken)
    {
        var used = taken.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var slug = Slug(label);
        var id = slug;
        for (var n = 2; used.Contains(id); n++) id = $"{slug}-{n}";
        return id;
    }
}

public sealed record ResolvedKey(int Number, BoardButton Button, ButtonAction Action, int? Position);

public sealed record TabBoard(
    IReadOnlyList<League> Leagues,
    IReadOnlyList<BoardButton> Buttons,
    IReadOnlyList<TabLayout> Layouts,
    IReadOnlyList<BoardDeck> Decks,
    int Revision = 0,
    [property: JsonIgnore] int Version = 0)
{
    public static readonly TabBoard Empty = new([], [], [], []);

    public bool IsEmpty => Leagues.Count == 0 && Buttons.Count == 0;

    public BoardButton? Button(string? id) =>
        id is null ? null : Buttons.FirstOrDefault(b => b.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    public BoardDeck? Deck(string? id) =>
        id is null ? null : Decks.FirstOrDefault(d => d.Id.Equals(id, StringComparison.OrdinalIgnoreCase));

    public BoardLayout LayoutFor(string deckId, string tab) =>
        Layouts.FirstOrDefault(l => l.DeckId.Equals(deckId, StringComparison.OrdinalIgnoreCase) && l.Tab == tab)?.Layout
            ?? BoardLayout.Empty;

    public BoardLayout LayoutOf(BoardDeck deck, string tab) => LayoutFor(deck.Id, tab);

    public IReadOnlyList<ResolvedKey> Resolve(BoardDeck deck, string tab, string league)
    {
        var keys = new Dictionary<int, ResolvedKey>();
        foreach (var layout in new[] { LayoutOf(deck, tab), deck.Fixed ?? BoardLayout.Empty })
        {
            foreach (var placement in layout.Placements)
            {
                if (keys.ContainsKey(placement.Number) || deck.Reserved(placement.Number)) continue;
                if (Button(placement.Button) is not { } button || !button.OfferedIn(league)) continue;
                keys[placement.Number] = new ResolvedKey(placement.Number, button, button.ActionIn(league), null);
            }
            foreach (var run in layout.Sequences)
            {
                var offered = run.Buttons.Select(Button).OfType<BoardButton>().Where(b => b.OfferedIn(league)).ToList();
                for (var index = 0; index < offered.Count; index++)
                {
                    var number = run.Start + index;
                    if (keys.ContainsKey(number) || deck.Reserved(number) || number > deck.Count) continue;
                    keys[number] = new ResolvedKey(number, offered[index], offered[index].ActionIn(league), index + 1);
                }
            }
        }
        return keys.Values.OrderBy(k => k.Number).ToList();
    }

    public string NewButtonId(string label) => ButtonIds.Next(label, Buttons.Select(b => b.Id));

    public BoardButton NewButton(string label) =>
        new(NewButtonId(label), label, DeckKey.DefaultColor, new ButtonAction(KeyKinds.Music));

    public IReadOnlyList<string> UsesOf(string buttonId)
    {
        bool Uses(BoardLayout layout) => layout.ButtonIds.Contains(buttonId, StringComparer.OrdinalIgnoreCase);
        var uses = Layouts
            .Where(l => Uses(l.Layout))
            .Select(l => $"{Deck(l.DeckId)?.Name ?? l.DeckId} · {BoardTabs.Label(l.Tab)}")
            .ToList();
        foreach (var deck in Decks)
            if (deck.Fixed is { } fixedLayer && Uses(fixedLayer)) uses.Add($"{deck.Name} · auf jedem Tab");
        return uses;
    }

    public TabBoard Validated()
    {
        Unique(Leagues.Select(l => l.Validated().Id), "Liga");
        var leagues = Leagues.Select(l => l.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Unique(Buttons.Select(b => b.Validated(leagues).Id), "Button");
        Unique(Decks.Select(d => d.Id), "Deck");
        foreach (var deck in Decks)
        {
            ValidationException.ThrowIfBlank(deck.Name, nameof(BoardDeck.Name), "Deck: Name");
            if (deck.Columns is < 1 or > 16 || deck.Rows is < 1 or > 8)
                throw new ValidationException(nameof(BoardDeck.Columns), $"Deck „{deck.Name}“: 1 bis 16 Spalten, 1 bis 8 Zeilen.");
            if (deck.Panic < 1 || deck.Panic > deck.Count || deck.Back < 1 || deck.Back > deck.Count || deck.Panic == deck.Back)
                throw new ValidationException(nameof(BoardDeck.PanicKey), $"Deck „{deck.Name}“: PANIC und Zurück brauchen zwei verschiedene Plätze im Raster.");
            Check(deck.Fixed ?? BoardLayout.Empty, deck, $"{deck.Name}, auf jedem Tab");
        }
        foreach (var layout in Layouts)
        {
            if (!BoardTabs.Known(layout.Tab))
                throw new ValidationException(nameof(TabLayout.Tab), $"Den Tab „{layout.Tab}“ gibt es nicht.");
            if (Deck(layout.DeckId) is { } deck)
                Check(layout.Layout, deck, $"{BoardTabs.Label(layout.Tab)} auf {deck.Name}");
        }
        return this;
    }

    private void Check(BoardLayout layout, BoardDeck deck, string where)
    {
        var taken = new HashSet<int>();
        void Claim(int number, string what)
        {
            if (number < 1 || number > deck.Count)
                throw new ValidationException(nameof(Placement.Number), $"{where}: {what} liegt ausserhalb des Rasters.");
            if (deck.Reserved(number))
                throw new ValidationException(nameof(Placement.Number), $"{where}: {what} liegt auf PANIC oder Zurück.");
            if (!taken.Add(number))
                throw new ValidationException(nameof(Placement.Number), $"{where}: Platz {number} ist doppelt belegt.");
        }
        foreach (var placement in layout.Placements)
        {
            if (Button(placement.Button) is null)
                throw new ValidationException(nameof(Placement.Button), $"{where}: den Button „{placement.Button}“ gibt es nicht.");
            Claim(placement.Number, $"Platz {placement.Number}");
        }
        foreach (var run in layout.Sequences)
        {
            ValidationException.ThrowIfBlank(run.Name, nameof(NumberedRun.Name), $"{where}: Name der Reihe");
            if (run.Buttons.FirstOrDefault(id => Button(id) is null) is { } missing)
                throw new ValidationException(nameof(NumberedRun.Buttons), $"{where}, Reihe „{run.Name}“: den Button „{missing}“ gibt es nicht.");
            foreach (var number in run.Footprint) Claim(number, $"Reihe „{run.Name}“");
        }
    }

    private static void Unique(IEnumerable<string> ids, string what)
    {
        var twice = ids.GroupBy(id => id, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
        if (twice is not null)
            throw new ValidationException(what, $"{what}: die Kennung „{twice.Key}“ gibt es zweimal.");
    }
}
