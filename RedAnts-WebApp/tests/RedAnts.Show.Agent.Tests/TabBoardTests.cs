using RedAnts.Show.Agent.Music;
using Microsoft.Extensions.Logging.Abstractions;
using RedAnts.Show.Agent.Cloud;
using RedAnts.Show.Agent.Deck;
using RedAnts.Show.Agent.Keys;
using RedAnts.Show.Agent.Led;
using RedAnts.Show.Agent.Vmix;

namespace RedAnts.Show.Agent.Tests;

public class TabBoardTests
{
    const string DeckId = "xl";

    static DeckLayout Page(string label, params DeckKey[] keys) =>
        new(DeckId, "XL", 4, 2, [new DeckPage(DeckPage.HomeId, label, null, keys)]);

    static readonly DeckLayout Waiting = Page("Bord nicht gestartet");

    const string StartHint = "Bord\nstarten";

    static TabDeckVariant Variant(string league, string tab, string label) =>
        new(DeckId, league, tab, Page(tab, new DeckKey(1, KeyKinds.Music, label, MusicId: label)));

    static readonly TabBoardPayload Board = new(
        [new TabChoice("lupl", "L-UPL"), new TabChoice("u21", "U21")],
        [new TabChoice("vor-spiel", "Vor dem Spiel"), new TabChoice("spiel", "Während dem Spiel")],
        "lupl",
        [
            Variant("lupl", "vor-spiel", "Mobiliar"),
            Variant("lupl", "spiel", "Tor"),
            Variant("u21", "vor-spiel", "Wartesong"),
            Variant("u21", "spiel", "Tor U21"),
        ]);

    static (Deck.Deck Deck, TabSession Tabs) Build(TabBoardPayload? board = null)
    {
        var store = new PayloadStore(NullLogger<PayloadStore>.Instance);
        var hall = Hall.Offline with { Id = "win4", Name = "Win4", Decks = [Waiting] };
        store.Apply(new AgentPayload(hall, Game.None, DateTimeOffset.Now, [], board ?? Board));
        var tabs = new TabSession(store, null);
        var states = new ShowStates(NullLogger<ShowStates>.Instance);
        var live = new LiveGame();
        var runner = new KeyRunner(store, live, states, new VmixLink(store, live, NullLogger<VmixLink>.Instance),
            new SednaLink(new AgentConfig(), store, NullLogger<SednaLink>.Instance), new MusicWatch(), NullLogger<KeyRunner>.Instance);
        return (new Deck.Deck(store, live, states, runner, NullLogger<Deck.Deck>.Instance, tabs), tabs);
    }

    static string FirstLabel(Deck.Deck deck) => deck.Slots(DeckId).First(s => s.Number == 1).Label;

    [Fact]
    public void Until_the_board_is_started_the_deck_asks_for_it()
    {
        var (deck, _) = Build();

        Assert.Equal(StartHint, FirstLabel(deck));
    }

    [Fact]
    public void Started_the_deck_shows_the_first_tab_of_the_league()
    {
        var (deck, tabs) = Build();

        tabs.Start("u21");

        Assert.Equal("Wartesong", FirstLabel(deck));
    }

    [Fact]
    public void A_tab_and_a_league_switch_the_deck()
    {
        var (deck, tabs) = Build();
        tabs.Start("lupl");

        tabs.Choose("spiel");
        Assert.Equal("Tor", FirstLabel(deck));

        tabs.ChooseLeague("u21");
        Assert.Equal("Tor U21", FirstLabel(deck));
    }

    [Fact]
    public void Stopping_asks_for_the_board_again()
    {
        var (deck, tabs) = Build();
        tabs.Start("lupl");

        tabs.Stop();

        Assert.Equal(StartHint, FirstLabel(deck));
    }

    [Fact]
    public void A_cloud_without_tabs_leaves_the_deck_empty()
    {
        var (deck, tabs) = Build(Board with { Variants = [] });

        tabs.Start("lupl");

        Assert.False(tabs.Active);
        Assert.Equal("", FirstLabel(deck));
    }

    [Fact]
    public void The_web_board_starts_the_deck_on_its_league_and_tab()
    {
        var (deck, tabs) = Build();

        tabs.Follow("u21", "spiel");

        Assert.True(tabs.Active);
        Assert.Equal("Tor U21", FirstLabel(deck));
    }

    [Fact]
    public void Without_icons_the_keys_carry_their_label_as_large_text()
    {
        var (deck, tabs) = Build();
        tabs.ShowIcons(false);

        tabs.Follow("u21", "spiel");

        var key = deck.Slots(DeckId).First(s => s.Number == 1);
        Assert.Equal("Tor U21", key.Label);
        Assert.NotNull(key.ImageKey);
        Assert.Null(DeckIcons.NameOf(key.ImageKey));
    }

    [Fact]
    public void A_text_key_renders_as_a_picture_for_the_streamdeck()
    {
        var png = DeckIcons.FromKey(DeckIcons.TextKey("Timeout Gast", 0xFFFFFF));

        Assert.NotNull(png);
        Assert.Equal(new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G' }, Convert.FromBase64String(png)[..4]);
    }

    [Fact]
    public void Following_the_web_board_keeps_the_icon_choice()
    {
        var (_, tabs) = Build();
        tabs.ShowIcons(false);

        tabs.Follow("lupl", "spiel");
        tabs.Start("u21");

        Assert.False(tabs.Icons);
    }

    [Fact]
    public void With_icons_a_key_without_icon_stays_plain_text()
    {
        var (deck, tabs) = Build();

        tabs.Follow("u21", "spiel");

        Assert.True(tabs.Icons);
        Assert.Null(deck.Slots(DeckId).First(s => s.Number == 1).ImageKey);
    }

    [Fact]
    public void A_saved_state_from_before_the_icon_choice_keeps_the_icons()
    {
        var file = Path.Combine(Path.GetTempPath(), $"tabs-{Guid.NewGuid():N}.json");
        File.WriteAllText(file, """{"active":true,"league":"u21","tab":"spiel"}""");
        try
        {
            var tabs = new TabSession(new PayloadStore(NullLogger<PayloadStore>.Instance), file);

            Assert.True(tabs.Icons);
        }
        finally { File.Delete(file); }
    }

    [Fact]
    public void An_unknown_league_falls_back_to_the_one_of_the_game()
    {
        var (_, tabs) = Build();

        tabs.Start("cup");

        Assert.Equal("lupl", tabs.League);
    }
}
