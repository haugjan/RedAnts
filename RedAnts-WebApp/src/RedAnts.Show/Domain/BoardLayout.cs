namespace RedAnts.Show.Domain;

public sealed record Placement(int Number, string Button);

public sealed record NumberedRun(string Id, string Name, int Start, IReadOnlyList<string> Buttons)
{
    public IEnumerable<int> Span => Enumerable.Range(Start, Buttons.Count);

    public IEnumerable<int> Footprint => Buttons.Count == 0 ? [Start] : Span;

    public int NextSlot => Start + Buttons.Count;
}

public sealed record BoardLayout(IReadOnlyList<Placement>? Keys = null, IReadOnlyList<NumberedRun>? Runs = null)
{
    public static readonly BoardLayout Empty = new();

    public IReadOnlyList<Placement> Placements => Keys ?? [];

    public IReadOnlyList<NumberedRun> Sequences => Runs ?? [];

    public IEnumerable<string> ButtonIds => Placements.Select(p => p.Button).Concat(Sequences.SelectMany(r => r.Buttons));

    public bool IsEmpty => Placements.Count == 0 && Sequences.Count == 0;

    public Placement? PlacementAt(int number) => Placements.FirstOrDefault(p => p.Number == number);

    public NumberedRun? RunAt(int number) => Sequences.FirstOrDefault(r => r.Footprint.Contains(number));

    public NumberedRun? Run(string? id) => Sequences.FirstOrDefault(r => r.Id == id);

    public bool Claimed(int number, string? exceptRun = null) =>
        PlacementAt(number) is not null
        || Sequences.Any(r => r.Id != exceptRun && r.Footprint.Contains(number));

    public bool IsFree(BoardDeck deck, int number, BoardLayout? behind = null, string? exceptRun = null) =>
        number >= 1 && number <= deck.Count
        && !deck.Reserved(number)
        && !Claimed(number, exceptRun)
        && (behind is null || !behind.Claimed(number));

    public BoardLayout Place(BoardDeck deck, int number, string button, BoardLayout? behind = null)
    {
        if (PlacementAt(number) is { } existing)
            return With(Placements.Select(p => p.Number == number ? existing with { Button = button } : p));
        Require(IsFree(deck, number, behind), $"Platz {number} ist nicht frei.");
        return With(Placements.Append(new Placement(number, button)));
    }

    public BoardLayout Remove(int number) => With(Placements.Where(p => p.Number != number));

    public BoardLayout Move(BoardDeck deck, int from, int to, BoardLayout? behind = null)
    {
        Require(PlacementAt(from) is not null, $"Auf Platz {from} liegt kein einzelner Button.");
        Require(IsFree(deck, to, behind), $"Platz {to} ist nicht frei.");
        return With(Placements.Select(p => p.Number == from ? p with { Number = to } : p));
    }

    public (BoardLayout Layout, string RunId) AddRun(BoardDeck deck, string name, int start, BoardLayout? behind = null)
    {
        var title = name.Trim();
        Require(title.Length > 0, "Bitte einen Namen für die Reihe angeben.");
        Require(IsFree(deck, start, behind), $"Platz {start} ist nicht frei, die Reihe braucht einen freien Startplatz.");
        var id = Domain.ButtonIds.Next(title, Sequences.Select(r => r.Id));
        return (With(runs: Sequences.Append(new NumberedRun(id, title, start, []))), id);
    }

    public BoardLayout AddToRun(BoardDeck deck, string runId, string button, BoardLayout? behind = null)
    {
        var run = Existing(runId);
        if (run.Buttons.Count > 0)
        {
            var next = run.NextSlot;
            Require(IsFree(deck, next, behind, runId),
                next > deck.Count
                    ? $"Reihe „{run.Name}“ reicht schon bis ans Ende des Rasters."
                    : $"Reihe „{run.Name}“ kann nicht wachsen: Platz {next} ist belegt.");
        }
        return Change(runId, r => r with { Buttons = [.. r.Buttons, button] });
    }

    public BoardLayout RemoveFromRun(string runId, int index) =>
        Change(runId, r => index < 0 || index >= r.Buttons.Count
            ? r
            : r with { Buttons = r.Buttons.Where((_, i) => i != index).ToList() });

    public BoardLayout Shift(string runId, int index, int delta) =>
        Change(runId, r =>
        {
            var target = index + delta;
            if (index < 0 || index >= r.Buttons.Count || target < 0 || target >= r.Buttons.Count) return r;
            var buttons = r.Buttons.ToList();
            (buttons[index], buttons[target]) = (buttons[target], buttons[index]);
            return r with { Buttons = buttons };
        });

    public BoardLayout RenameRun(string runId, string name)
    {
        var title = name.Trim();
        Require(title.Length > 0, "Bitte einen Namen für die Reihe angeben.");
        return Change(runId, r => r with { Name = title });
    }

    public BoardLayout MoveRun(BoardDeck deck, string runId, int start, BoardLayout? behind = null)
    {
        var run = Existing(runId);
        Require(start >= 1 && start <= deck.Count, $"Platz {start} liegt ausserhalb des Rasters.");
        var moved = run with { Start = start };
        var blocked = moved.Footprint.FirstOrDefault(n => !IsFree(deck, n, behind, runId));
        Require(blocked == 0, blocked > deck.Count
            ? $"Ab Platz {start} passt die Reihe „{run.Name}“ nicht mehr ins Raster."
            : $"Ab Platz {start} stösst die Reihe „{run.Name}“ auf Platz {blocked}, der belegt ist.");
        return Change(runId, _ => moved);
    }

    public BoardLayout DeleteRun(string runId) => With(runs: Sequences.Where(r => r.Id != runId));

    private NumberedRun Existing(string runId) =>
        Run(runId) ?? throw new ValidationException(nameof(NumberedRun.Id), "Diese Reihe gibt es nicht mehr.");

    private BoardLayout Change(string runId, Func<NumberedRun, NumberedRun> change) =>
        With(runs: Sequences.Select(r => r.Id == runId ? change(r) : r));

    private BoardLayout With(IEnumerable<Placement>? keys = null, IEnumerable<NumberedRun>? runs = null) =>
        new((keys ?? Placements).OrderBy(p => p.Number).ToList(), (runs ?? Sequences).ToList());

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new ValidationException(nameof(Placement.Number), message);
    }
}

public sealed record TabLayout(string DeckId, string Tab, BoardLayout Layout);

public sealed record BoardDeck(
    string Id,
    string Name,
    int Columns,
    int Rows,
    BoardLayout? Fixed = null,
    int PanicKey = 0,
    int BackKey = 0)
{
    public int Count => Columns * Rows;

    public int Panic => PanicKey > 0 ? PanicKey : Count;

    public int Back => BackKey > 0 ? BackKey : Count - Columns + 1;

    public bool Reserved(int number) => number == Panic || number == Back;
}
