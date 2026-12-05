using System.Text.Json;
using RedAnts.Show.Domain;

namespace RedAnts.Show.Infrastructure.Content;

public static class TabBoardPerDeckLayouts
{
    public const string Key = "Show:TabBoard:Upgrade:PerDeckLayouts";
    public const string BackupKey = "Show:TabBoard:Before:PerDeckLayouts";

    private sealed record FormerLayout(string? Tab, int Columns, int Rows, BoardLayout? Layout);

    private sealed record FormerDeck(string? Id, bool? FollowsTab, BoardLayout? Own);

    private sealed record FormerBoard(IReadOnlyList<FormerDeck>? Decks, IReadOnlyList<FormerLayout>? Layouts);

    public static TabBoard From(TabBoard board, string? json)
    {
        if (Read(json) is not { } former) return board;
        var layouts = new List<TabLayout>();
        foreach (var deck in board.Decks)
        {
            var was = former.Decks?.FirstOrDefault(d => string.Equals(d.Id, deck.Id, StringComparison.OrdinalIgnoreCase));
            if (was is { FollowsTab: false })
            {
                if (was.Own is { } own && own.ButtonIds.Any())
                    layouts.AddRange(BoardTabs.All.Select(tab => new TabLayout(deck.Id, tab.Id, own)));
                continue;
            }
            layouts.AddRange((former.Layouts ?? [])
                .Where(l => BoardTabs.Known(l.Tab) && l.Columns == deck.Columns && l.Rows == deck.Rows && l.Layout is not null)
                .Select(l => new TabLayout(deck.Id, l.Tab!, l.Layout!)));
        }
        return board with { Layouts = layouts };
    }

    private static FormerBoard? Read(string? json)
    {
        if (json is not { Length: > 0 }) return null;
        try { return JsonSerializer.Deserialize<FormerBoard>(json, ShowJson.Options); }
        catch (JsonException) { return null; }
    }
}
