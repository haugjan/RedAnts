using RedAnts.Show.Domain;

namespace RedAnts.Show.Features.Board;

public sealed record PickerKey(int Number, string Kind, string Label, string Color, Player? Player = null, string Value = "", string? Icon = null)
{
    public const string Head = "head";
    public const string Choice = "player";
    public const string Without = "without";
    public const string Length = "length";
    public const string Digit = "digit";
    public const string Erase = "erase";
    public const string Done = "done";
    public const string Back = "back";
    public const string Panic = "panic";
    public const string Taken = "taken";
    public const string Empty = "empty";

    public bool Presses => Kind is not (Head or Taken or Panic or Empty);

    public IReadOnlyList<string> Lines => Label.Split('\n');

    public bool Light => Color is PickerKeys.HomeColor or PickerKeys.AwayColor or PickerKeys.ActiveColor;
}

public static class PickerKeys
{
    public const string HomeColor = "#FF7C80";
    public const string AwayColor = "#A6C9EC";
    public const string HeadColor = "#1A1A1A";
    public const string ActiveColor = "#FFD400";
    public const string NeutralColor = "#555555";
    public const string BackColor = "#1E7B34";
    public const string PanicColor = "#FF0000";

    static readonly string[] Keypad = ["1", "2", "3", "4", "5", "6", "7", "8", "9", "0"];

    static readonly IReadOnlyDictionary<string, string> LengthIcons = new Dictionary<string, string>
    {
        ["2'"] = "strafe-2min",
        ["2'+2'"] = "strafe-2-2min",
        ["10'"] = "strafe-10min",
        ["Spieldauer"] = "spieldauerstrafe-karte",
    };

    public static int BackOf(BoardDeck deck) => deck.Panic == 1 ? deck.Back : 1;

    public static IReadOnlyList<PickerKey> Of(BoardDeck deck, PreviewPick pick, PreviewTeams teams, IReadOnlyList<Player> roster,
        string entry = "", IReadOnlySet<int>? done = null, Player? taken = null)
    {
        var back = BackOf(deck);
        var places = Enumerable.Range(1, deck.Count).Where(n => n != back && n != deck.Panic).ToList();
        var keys = new List<PickerKey>
        {
            new(back, PickerKey.Back, "◀ Zurück", BackColor),
            new(deck.Panic, PickerKey.Panic, "🚨 PANIC", PanicColor),
        };
        if (places.Count < 2) return keys;
        var color = pick.Side == "away" ? AwayColor : HomeColor;
        var team = teams.ShortOf(pick.Side);
        var head = places[0];
        var rest = places.Skip(1).ToList();

        if (pick.ChoosesLength)
        {
            keys.Add(new(head, PickerKey.Head, $"Strafe {team}\nStrafart?", HeadColor));
            var lengths = BoardPreview.Penalties.Take(rest.Count).Select((length, i) =>
                new PickerKey(rest[i], PickerKey.Length, length, pick.Suggested is not null && length == pick.Penalty ? ActiveColor : color,
                    Value: length, Icon: LengthIcons.GetValueOrDefault(length)));
            keys.AddRange(lengths);
            return keys;
        }

        var prompt = Prompt(pick, team);
        if (pick.Many)
        {
            keys.Add(new(head, PickerKey.Head, prompt, HeadColor));
            var slots = rest.Take(rest.Count - 1).ToList();
            keys.AddRange(roster.Take(slots.Count).Select((player, i) =>
                new PickerKey(slots[i], PickerKey.Choice, Label(player), done?.Contains(player.Number) == true ? ActiveColor : color, player)));
            keys.Add(new(rest[^1], PickerKey.Done, "✓ Fertig", BackColor));
            return keys;
        }

        var extras = new List<PickerKey>();
        if (pick.Suggested is { } suggested && suggested.Number != taken?.Number)
            extras.Add(new(0, PickerKey.Choice, $"wie 1. Knopf\n{Label(suggested)}", ActiveColor, suggested));
        if (pick.Without is { } without) extras.Add(new(0, PickerKey.Without, without, color));

        var keypad = roster.Count + extras.Count > rest.Count && rest.Count >= Keypad.Length + 1 + extras.Count;
        if (!keypad)
        {
            keys.Add(new(head, PickerKey.Head, prompt, HeadColor));
            var room = rest.Count - extras.Count;
            var index = 0;
            var leading = extras.Where(e => e.Kind == PickerKey.Choice).ToList();
            foreach (var extra in leading) keys.Add(extra with { Number = rest[index++] });
            extras.RemoveAll(leading.Contains);
            foreach (var player in roster.Take(room))
                keys.Add(player.Number == taken?.Number
                    ? new(rest[index++], PickerKey.Taken, Label(player), NeutralColor, player)
                    : new(rest[index++], PickerKey.Choice, Label(player), color, player));
            foreach (var extra in extras) keys.Add(extra with { Number = rest[index++] });
            return keys;
        }

        var found = int.TryParse(entry, out var number) ? roster.FirstOrDefault(p => p.Number == number) : null;
        keys.Add(entry.Length == 0
            ? new(head, PickerKey.Head, $"{prompt}\nNummer tippen", HeadColor)
            : found is null
                ? new(head, PickerKey.Head, $"#{entry}\n?", NeutralColor)
                : found.Number == taken?.Number
                    ? new(head, PickerKey.Taken, $"#{found.Number}\nschoss das Tor", NeutralColor, found)
                    : new(head, PickerKey.Choice, $"#{found.Number} ✓\n{Short(found.Name)}", ActiveColor, found));
        for (var i = 0; i < Keypad.Length; i++)
            keys.Add(new(rest[i], PickerKey.Digit, Keypad[i], NeutralColor, Value: Keypad[i]));
        keys.Add(new(rest[Keypad.Length], PickerKey.Erase, "⌫", NeutralColor));
        for (var i = 0; i < extras.Count; i++)
            keys.Add(extras[i] with { Number = rest[Keypad.Length + 1 + i] });
        return keys;
    }

    public static string Type(string entry, string? digit) =>
        digit is null
            ? entry.Length > 0 ? entry[..^1] : ""
            : entry.Length >= 2 ? digit : entry + digit;

    static string Prompt(PreviewPick pick, string team) => pick.Purpose switch
    {
        PreviewPick.ScorerLive => $"Tor {team}\nTorschützin?",
        PreviewPick.ScorerLed => $"Tor {team}\nauf LED",
        PreviewPick.AssistLed => $"Assist {team}\nauf LED",
        PreviewPick.PenaltyLive => $"Strafe {pick.Penalty}\nwer?",
        PreviewPick.PenaltyLed => $"Strafe {pick.Penalty}\nauf LED",
        PreviewPick.Best => $"Best Player\n{team}",
        PreviewPick.Starting6 => $"Starting Six\n{team}",
        _ => $"Auf LED\n{team}",
    };

    static string Label(Player player) => $"{(player.Number > 0 ? player.Number : "–")}\n{Short(player.Name)}";

    public static string Short(string name)
    {
        if (name.Length <= 12) return name;
        var space = name.IndexOf(' ');
        if (space < 1) return name[..12];
        var first = name[..space];
        var family = name[(space + 1)..].TrimStart();
        var shortened = family.Length > 0 ? $"{first} {family[0]}." : first;
        return shortened.Length <= 12 ? shortened : first[..Math.Min(first.Length, 12)];
    }
}
