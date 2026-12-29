using Microsoft.Extensions.Logging.Abstractions;
using RedAnts.Show.Agent.Cloud;
using RedAnts.Show.Agent.Keys;
using RedAnts.Show.Agent.Led;
using RedAnts.Show.Agent.Music;
using RedAnts.Show.Agent.Vmix;

namespace RedAnts.Show.Agent.Tests;

// Beide Aufstellungen auf einer Seite: oben die Gäste, darunter wir. Der Bediener geht mit
// «Weiter» durch, und wo die Seite wechselt, wechselt auch die Musik.
public class StartingSixPageTests
{
    const string DeckId = "xl";

    static readonly GameTeam RedAnts = GameTeam.Empty with
    {
        ShortName = "RA",
        Players = [new Player(30, "Goalie Eins"), new Player(7, "Anna Habersaat"), new Player(9, "Ida Sundberg"),
            new Player(12, "Lea Muster"), new Player(14, "Mia Beispiel"), new Player(21, "Zoe Test")],
        Starting6 = [30, 7, 9, 12, 14, 21],
    };

    static readonly GameTeam Guests = GameTeam.Empty with
    {
        ShortName = "GEG",
        Players = [new Player(1, "Gast Eins"), new Player(2, "Gast Zwei"), new Player(3, "Gast Drei"),
            new Player(4, "Gast Vier"), new Player(5, "Gast Fünf"), new Player(6, "Gast Sechs")],
        Starting6 = [1, 2, 3, 4, 5, 6],
    };

    static readonly MusicItem Heim = new("m-heim", "Starting Six Red Ants", "", 1, false, "[]");
    static readonly MusicItem Gast = new("m-gast", "Starting Six Gegner", "", 1, false, "[]");

    static Deck.Deck Board(params DeckKey[] eigene)
    {
        var keys = eigene.Length > 0 ? eigene : new[]
        {
            new DeckKey(2, KeyKinds.Special, "Starting 6 Gast", Special: SpecialKeys.Starting6Away,
                Steps: [new KeyStep(KeyActions.MusicPlay, Gast.Id)]),
            new DeckKey(3, KeyKinds.Special, "Starting 6 RA", Special: SpecialKeys.Starting6Home,
                Steps: [new KeyStep(KeyActions.MusicPlay, Heim.Id)]),
        };
        var layout = new DeckLayout(DeckId, "XL", 8, 4, [new DeckPage(DeckPage.HomeId, "Startseite", null, keys)], PanicKey: 25, BackKey: 17);
        var store = new PayloadStore(NullLogger<PayloadStore>.Instance);
        var hall = Hall.Offline with
        {
            Id = "win4",
            TeamId = 1,
            Decks = [layout],
            Offered = new HallCapabilities(Sound: true, Led: true, Players: true),
            PlayerAnimations = true,
        };
        store.Apply(new AgentPayload(hall, Game.None with { Id = "1", Home = RedAnts with { TeamId = 1 }, Away = Guests },
            DateTimeOffset.Now, [Heim, Gast]));
        var states = new ShowStates(NullLogger<ShowStates>.Instance);
        var live = new LiveGame();
        var runner = new KeyRunner(store, live, states,
            new VmixLink(store, live, NullLogger<VmixLink>.Instance),
            new SednaLink(new AgentConfig(), store, NullLogger<SednaLink>.Instance),
            new MusicWatch(), NullLogger<KeyRunner>.Instance);
        return new Deck.Deck(store, live, states, runner, NullLogger<Deck.Deck>.Instance);
    }

    static List<string> Labels(Deck.Deck deck) => deck.Slots(DeckId).Select(s => s.Label).ToList();

    static Task PressLabel(Deck.Deck deck, string label) =>
        deck.PressAsync(DeckId, deck.Slots(DeckId).Single(s => s.Label == label).Number);

    static string? Lit(Deck.Deck deck) =>
        deck.Slots(DeckId).FirstOrDefault(s => s.Active && s.Label.Contains('\n'))?.Label;

    [Fact]
    public async Task Both_line_ups_stand_on_the_same_page()
    {
        var deck = Board();

        await PressLabel(deck, "Starting 6 Gast");
        var slots = deck.Slots(DeckId);

        Assert.Equal("GEG", slots.Single(s => s.Number == 2).Label);
        Assert.Equal("1\nGast Eins", slots.Single(s => s.Number == 3).Label);
        Assert.Equal("RA", slots.Single(s => s.Number == 10).Label);
        Assert.Equal("30\nGoalie Eins", slots.Single(s => s.Number == 11).Label);
        Assert.Contains("▶▶ Weiter", Labels(deck));
    }

    [Fact]
    public async Task Next_walks_through_the_guests_and_then_changes_sides()
    {
        var deck = Board();

        await PressLabel(deck, "Starting 6 Gast");
        for (var i = 0; i < 6; i++) await PressLabel(deck, "▶▶ Weiter");

        Assert.Equal("6\nGast Sechs", Lit(deck));

        await PressLabel(deck, "▶▶ Weiter");
        await Task.Delay(100);

        Assert.Equal(Heim.Id, deck.MusicId);
        Assert.Null(Lit(deck));

        await PressLabel(deck, "▶▶ Weiter");

        Assert.Equal("30\nGoalie Eins", Lit(deck));
    }

    [Fact]
    public async Task A_player_of_the_other_side_brings_her_own_music()
    {
        var deck = Board();

        await PressLabel(deck, "Starting 6 Gast");
        await PressLabel(deck, "3\nGast Drei");
        Assert.Equal(Gast.Id, deck.MusicId);

        await PressLabel(deck, "12\nLea Muster");
        await Task.Delay(100);

        Assert.Equal(Heim.Id, deck.MusicId);
        Assert.Equal("12\nLea Muster", Lit(deck));
    }

    // Eine Taste fuer beide Aufstellungen: ihr erstes Stueck gehoert den Gaesten, ihr letztes
    // uns. So braucht das Deck nur noch eine Taste dafuer.
    [Fact]
    public async Task One_key_for_both_sides_carries_both_tracks()
    {
        var eine = new DeckKey(2, KeyKinds.Special, "Starting Six", Special: SpecialKeys.Starting6Away,
            Steps: [new KeyStep(KeyActions.MusicPlay, Gast.Id), new KeyStep(KeyActions.MusicPlay, Heim.Id)]);
        var deck = Board(eine);

        await PressLabel(deck, "Starting Six");
        await Task.Delay(50);
        Assert.Equal(Gast.Id, deck.MusicId);

        for (var i = 0; i < 7; i++) await PressLabel(deck, "▶▶ Weiter");
        await Task.Delay(50);

        Assert.Equal(Heim.Id, deck.MusicId);
    }

    [Fact]
    public async Task After_our_last_player_the_deck_goes_home()
    {
        var deck = Board();

        await PressLabel(deck, "Starting 6 RA");
        for (var i = 0; i < 6; i++) await PressLabel(deck, "▶▶ Weiter");
        await PressLabel(deck, "✓ Fertig");

        Assert.Contains("Starting 6 RA", Labels(deck));
        Assert.DoesNotContain("▶▶ Weiter", Labels(deck));
    }
}
