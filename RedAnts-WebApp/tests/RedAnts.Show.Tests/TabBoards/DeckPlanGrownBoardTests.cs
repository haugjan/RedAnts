using RedAnts.Show.Domain;
using RedAnts.Show.Infrastructure.Content;
using Xunit;

namespace RedAnts.Show.Tests.TabBoards;

// Das Bord in der Halle ist gewachsen: dort heissen Tasten anders, und einige Abläufe sind von
// Hand gebaut. Die Spieltags-Belegung muss sie finden, statt eine zweite daneben zu stellen.
public class DeckPlanGrownBoardTests
{
    static TabBoard Grown()
    {
        var stored = DeckPlanBoard.Stored();
        var umbenannt = stored.Buttons.Select(b => b.Id switch
        {
            TabBoardPhases.Gastro => b with { Id = "werbung-gastro-win4", Label = "Gastro (Win4)" },
            "mobiliar-unihockey" => b with { Id = "mobiliar", Label = "Jingle Mobiliar" },
            "wartesong-bis-teams-bereit" => b with { Id = "wartesong-bis-team-bereit", Label = "Wartesong" },
            TabBoardPhases.LidlWelcome => b with { Id = "lidl-werbung", Label = "Jingle LIDL Anfang" },
            TabBoardPhases.LidlBreak => b with { Id = "neuer-button-5", Label = "Jingle LIDL Pause" },
            TabBoardPhases.LidlEnd => b with { Id = "neuer-button-6", Label = "Jingle LIDL Ende" },
            TabBoardPhases.AfterMusic => b with { Id = "nach-spiel-sieg", Label = "Nach Spiel (Sieg)" },
            "nach-dem-spiel-niederlage-red-ants" => b with { Id = "nach-spiel-niederlage", Label = "Nach Spiel (Niederlage)" },
            _ => b,
        }).ToList();

        // Von Hand gebaute Abläufe, die es auf dem gewachsenen Bord schon gibt.
        umbenannt.Add(new BoardButton("pausenablauf", "1. Pause Ablauf (mit Gewinnspiel)", "#000",
            new ButtonAction(KeyKinds.Steps, Steps: []), Leagues: [TabBoardStart.Lupl]));
        umbenannt.Add(new BoardButton("neuer-button-9", "Pause (ohne Gewinnspiel)", "#000",
            new ButtonAction(KeyKinds.Steps, Steps: [])));
        umbenannt.Add(new BoardButton("neuer-button-7", "2. Pause Ablauf (Teil 1)", "#000",
            new ButtonAction(KeyKinds.Steps, Steps: [])));
        umbenannt.Add(new BoardButton("neuer-button-8", "2. Pause Ablauf (Teil 2)", "#000",
            new ButtonAction(KeyKinds.Steps, Steps: [])));
        return stored with { Buttons = umbenannt };
    }

    static TabBoard Planned() => DeckPlanTopUp.Fill(Grown(), DeckPlanBoard.Media(), DeckPlanBoard.Music)!;

    [Fact]
    public void No_key_is_created_twice()
    {
        var board = Planned();

        foreach (var label in new[] { "Gastro (Win4)", "Pause (ohne Gewinnspiel)", "2. Pause (1. Teil)", "2. Pause (2. Teil)", "Nach Spiel (Sieg)" })
            Assert.Single(board.Buttons, b => b.Label.Equals(label, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void The_keys_that_were_renamed_in_the_hall_are_found_again()
    {
        var board = Planned();
        var layout = board.LayoutFor(TabBoardStart.XlDeck, BoardTabs.Before);

        Assert.Equal("werbung-gastro-win4", layout.PlacementAt(2)!.Button);
        var run = Assert.Single(layout.Sequences);
        Assert.Equal(["mobiliar", "wartesong-bis-team-bereit", "lidl-werbung", "einlaufmusik", "torbeschwoerung",
            TabBoardPhases.StartingSix(false), TabBoardPhases.StartingSix(true), "bully"], run.Buttons);
    }

    [Fact]
    public void The_hand_built_breaks_get_the_planned_steps()
    {
        var board = Planned();
        var layout = board.LayoutFor(TabBoardStart.XlDeck, BoardTabs.Break);

        Assert.Equal("pausenablauf", layout.PlacementAt(1)!.Button);
        Assert.Equal("neuer-button-9", layout.PlacementAt(2)!.Button);
        Assert.Contains(board.Button("pausenablauf")!.Action.Sequence, s => s.Action == KeyActions.LedLoop);
        Assert.Contains(board.Button("neuer-button-9")!.Action.Sequence, s => s.Action == KeyActions.WaitForMusic);
    }

    [Fact]
    public void The_second_break_finds_both_of_its_parts()
    {
        var layout = Planned().LayoutFor(TabBoardStart.XlDeck, BoardTabs.SecondBreak);

        Assert.Equal("neuer-button-7", layout.PlacementAt(2)!.Button);
        Assert.Equal("neuer-button-8", layout.PlacementAt(4)!.Button);
    }

    [Fact]
    public void After_the_game_keeps_the_names_the_hall_uses()
    {
        var layout = Planned().LayoutFor(TabBoardStart.XlDeck, BoardTabs.After);

        Assert.Equal("neuer-button-6", layout.PlacementAt(3)!.Button);
        Assert.Equal("nach-spiel-sieg", layout.PlacementAt(4)!.Button);
        Assert.Equal("nach-spiel-niederlage", layout.PlacementAt(5)!.Button);
    }

    [Fact]
    public void The_grown_board_stays_valid()
    {
        Planned().Validated();
    }

    // Auf dem gewachsenen Bord trägt die Einlaufmusik ihre Musik nur in den Liga-Fassungen.
    // Die Belegung darf sie nicht verlieren, bloss weil die Basis-Taste keine hat.
    [Fact]
    public void A_key_whose_music_lives_only_in_its_leagues_keeps_it()
    {
        var grown = Grown();
        var ohneBasis = grown.Buttons.Select(b => b.Id == DeckPlanButtons.Entrance.Id
            ? b with
            {
                Action = new ButtonAction(KeyKinds.Steps, Steps: [new KeyStep(KeyActions.LedMedium, "vorlage:noise")]),
                PerLeague = new Dictionary<string, ButtonAction>(StringComparer.OrdinalIgnoreCase)
                {
                    [TabBoardStart.Lupl] = new(KeyKinds.Steps, Steps: [new KeyStep(KeyActions.MusicPlay, "m-entry-lupl")]),
                    [TabBoardStart.U21] = new(KeyKinds.Steps, Steps: [new KeyStep(KeyActions.MusicPlay, "m-entry-u21")]),
                },
            }
            : b).ToList();

        var board = DeckPlanTopUp.Fill(grown with { Buttons = ohneBasis }, DeckPlanBoard.Media(), DeckPlanBoard.Music)!;
        var key = board.Button(DeckPlanButtons.Entrance.Id)!;

        Assert.Equal("m-entry-lupl", key.PerLeague![TabBoardStart.Lupl].Sequence.Single(s => s.Action == KeyActions.MusicPlay).Target);
        Assert.Equal("m-entry-u21", key.PerLeague[TabBoardStart.U21].Sequence.Single(s => s.Action == KeyActions.MusicPlay).Target);
        Assert.Equal("vorlage:noise", key.PerLeague[TabBoardStart.Lupl].Sequence[0].Target);
        Assert.DoesNotContain(key.Action.Sequence, s => s.Action == KeyActions.MusicPlay);
    }
}
