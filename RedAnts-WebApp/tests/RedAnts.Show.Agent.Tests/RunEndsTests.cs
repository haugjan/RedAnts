using Microsoft.Extensions.Logging.Abstractions;
using RedAnts.Show.Agent.Cloud;
using RedAnts.Show.Agent.Keys;
using RedAnts.Show.Agent.Led;
using RedAnts.Show.Agent.Music;
using RedAnts.Show.Agent.Vmix;

namespace RedAnts.Show.Agent.Tests;

// Eine Taste nach der anderen: ein neuer Druck beendet den Ablauf, der noch wartet. Ohne das
// hält die alte Folge ihre Taste gelb und schickt die Wand später mitten im neuen Bild heim.
public class RunEndsTests
{
    const string DeckId = "xl";

    static readonly MusicItem Eins = new("m1", "Eins", "", 1, false, "[]");
    static readonly MusicItem Zwei = new("m2", "Zwei", "", 1, false, "[]");

    static Deck.Deck Board(params DeckKey[] keys)
    {
        var layout = new DeckLayout(DeckId, "XL", 8, 4, [new DeckPage(DeckPage.HomeId, "Startseite", null, keys)]);
        var store = new PayloadStore(NullLogger<PayloadStore>.Instance);
        var hall = Hall.Offline with
        {
            Id = "win4",
            Decks = [layout],
            Offered = new HallCapabilities(Sound: true, Clock: false, Vmix: false, Led: false),
        };
        store.Apply(new AgentPayload(hall, Game.None, DateTimeOffset.Now, [Eins, Zwei]));
        var states = new ShowStates(NullLogger<ShowStates>.Instance);
        var live = new LiveGame();
        var runner = new KeyRunner(store, live, states,
            new VmixLink(store, live, NullLogger<VmixLink>.Instance),
            new SednaLink(new AgentConfig(), store, NullLogger<SednaLink>.Instance),
            new MusicWatch(), NullLogger<KeyRunner>.Instance);
        return new Deck.Deck(store, live, states, runner, NullLogger<Deck.Deck>.Instance);
    }

    // Eine Folge, die auf ihre Musik wartet: sie bleibt stehen, bis das Bord meldet, dass
    // nichts mehr läuft, und genau darin muss ein neuer Tastendruck sie unterbrechen.
    static DeckKey Waits(int number, string label, string music) =>
        new(number, KeyKinds.Steps, label, "#000", Steps:
        [
            new KeyStep(KeyActions.MusicPlay, music),
            new KeyStep(KeyActions.WaitForMusic),
        ]);

    static bool Lit(Deck.Deck deck, int number) =>
        deck.Slots(DeckId).FirstOrDefault(slot => slot.Number == number)?.Active ?? false;

    [Fact]
    public async Task A_second_press_ends_the_run_that_is_still_waiting()
    {
        var deck = Board(Waits(1, "Erste", Eins.Id), Waits(2, "Zweite", Zwei.Id));

        await deck.PressAsync(DeckId, 1);
        await Task.Delay(200);
        Assert.True(Lit(deck, 1), "die erste Taste müsste laufen");

        await deck.PressAsync(DeckId, 2);
        await Task.Delay(400);

        Assert.False(Lit(deck, 1), "die erste Taste läuft immer noch");
        Assert.True(Lit(deck, 2), "die zweite Taste müsste laufen");
    }

    // Die Musik der neuen Taste kommt erst nach einem Bild, das gebaut werden muss. Bis dahin
    // darf das alte Stück nicht weiterlaufen und seine Taste nicht gelb bleiben.
    [Fact]
    public async Task The_old_music_stops_the_moment_the_next_key_is_pressed()
    {
        var spaet = new DeckKey(2, KeyKinds.Steps, "Spät", "#000", Steps:
        [
            new KeyStep(KeyActions.Wait, Ms: 3000),
            new KeyStep(KeyActions.MusicPlay, Zwei.Id),
        ]);
        var deck = Board(new DeckKey(1, KeyKinds.Music, "Erste", "#000", MusicId: Eins.Id), spaet);

        await deck.PressAsync(DeckId, 1);
        await Task.Delay(200);
        Assert.True(Lit(deck, 1), "die Musiktaste müsste leuchten");

        await deck.PressAsync(DeckId, 2);
        await Task.Delay(200);

        Assert.False(Lit(deck, 1), "die alte Musik läuft immer noch");
    }

    // Dieselbe Musik noch einmal: kein Stottern, die Taste bleibt wie sie ist.
    [Fact]
    public async Task The_same_music_is_not_interrupted()
    {
        var gleiche = new DeckKey(2, KeyKinds.Steps, "Gleiche", "#000", Steps:
        [
            new KeyStep(KeyActions.MusicPlay, Eins.Id),
            new KeyStep(KeyActions.WaitForMusic),
        ]);
        var deck = Board(new DeckKey(1, KeyKinds.Music, "Erste", "#000", MusicId: Eins.Id), gleiche);

        await deck.PressAsync(DeckId, 1);
        await Task.Delay(200);
        await deck.PressAsync(DeckId, 2);
        await Task.Delay(200);

        Assert.True(Lit(deck, 1), "dieselbe Musik müsste weiterlaufen");
    }

    [Fact]
    public async Task Panic_ends_the_run_too()
    {
        var deck = Board(Waits(1, "Erste", Eins.Id));

        await deck.PressAsync(DeckId, 1);
        await Task.Delay(200);
        Assert.True(Lit(deck, 1));

        await deck.PanicAsync(CancellationToken.None);
        await Task.Delay(400);

        Assert.False(Lit(deck, 1));
    }

    // Eine Musiktaste auf dem Bord geht nicht durch den Agenten, sondern spielt im Browser.
    // Auch sie muss den Ablauf beenden, der noch läuft.
    [Fact]
    public async Task Music_pressed_on_the_board_ends_the_run()
    {
        var deck = Board(Waits(1, "Erste", Eins.Id));

        await deck.PressAsync(DeckId, 1);
        await Task.Delay(200);
        Assert.True(Lit(deck, 1));

        deck.NoteFromBoard(Zwei.Id);
        await Task.Delay(400);

        Assert.False(Lit(deck, 1));
    }
}
