using RedAnts.Show.Agent.Music;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using RedAnts.Show.Agent.Cloud;
using RedAnts.Show.Agent.Keys;
using RedAnts.Show.Agent.Led;
using RedAnts.Show.Agent.Vmix;

namespace RedAnts.Show.Agent.Tests;

public class LedTests
{
    static readonly GameTeam Home = GameTeam.Empty with
    {
        LongName = "Red Ants",
        ShortName = "RA",
        Players = [new Player(7, "Nina Muster")],
    };

    static readonly Game Match = Game.None with { Id = "1", Home = Home };

    static KeyRunner Build(int port, bool led = true, IReadOnlyList<LedTemplate>? templates = null)
    {
        var store = new PayloadStore(NullLogger<PayloadStore>.Instance);
        var hall = Hall.Offline with
        {
            Id = "win4",
            Offered = new HallCapabilities(Sound: true, Clock: false, Vmix: false, Led: led),
            Devices = new HallDevices(SednaHost: "127.0.0.1", SednaPort: port),
            LedTemplates = templates ?? [new LedTemplate("spielerin", "start playlist -n \"Spielerin {team.short} {player.number}\" -o")],
        };
        store.Apply(new AgentPayload(hall, Match with { Away = GameTeam.Empty with { ShortName = "GEG", Players = [new Player(5, "Gast")] } }, DateTimeOffset.Now, []));
        var live = new LiveGame();
        return new KeyRunner(store, live, new ShowStates(NullLogger<ShowStates>.Instance),
            new VmixLink(store, live, NullLogger<VmixLink>.Instance),
            new SednaLink(new AgentConfig(), store, NullLogger<SednaLink>.Instance), new MusicWatch(),
            NullLogger<KeyRunner>.Instance);
    }

    static async Task<string> HeardAsync(TcpListener listener, CancellationToken stop)
    {
        using var client = await listener.AcceptTcpClientAsync(stop);
        var buffer = new byte[256];
        var read = await client.GetStream().ReadAsync(buffer, stop);
        return Encoding.UTF8.GetString(buffer, 0, read).Trim();
    }

    [Fact]
    public async Task The_chosen_player_goes_to_the_led_wall_with_her_number()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var heard = HeardAsync(listener, stop.Token);

        var runner = Build(port);
        await runner.ShowPlayerOnLedAsync(new KeyContext("home", Home.Players[0], Event: "goal"), stop.Token);

        Assert.Equal("start playlist -n \"Spielerin RA 7\" -o", await heard);
        listener.Stop();
    }

    [Fact]
    public async Task A_hall_without_a_led_wall_sends_nothing()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        var runner = Build(port, led: false);
        await runner.ShowPlayerOnLedAsync(new KeyContext("home", Home.Players[0]), CancellationToken.None);

        Assert.False(listener.Pending());
        listener.Stop();
    }

    [Fact]
    public async Task Without_a_player_nothing_goes_out()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        var runner = Build(port);
        await runner.ShowPlayerOnLedAsync(new KeyContext("home"), CancellationToken.None);

        Assert.False(listener.Pending());
        listener.Stop();
    }

    [Fact]
    public async Task A_top_scorer_without_a_number_never_goes_to_the_led_wall()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        var runner = Build(port);
        await runner.ShowPlayerOnLedAsync(new KeyContext("home", new Player(0, "Annika Morf"), Event: "goal"), CancellationToken.None);

        Assert.False(listener.Pending());
        listener.Stop();
    }

    [Fact]
    public async Task An_unreachable_led_wall_does_not_break_the_key()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();

        var runner = Build(port);

        await runner.ShowPlayerOnLedAsync(new KeyContext("home", Home.Players[0]), CancellationToken.None);
    }

    [Fact]
    public async Task A_guest_player_never_goes_to_the_led_wall()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        var runner = Build(port);
        await runner.ShowPlayerOnLedAsync(new KeyContext("away", new Player(5, "Gast")), CancellationToken.None);

        Assert.False(listener.Pending());
        listener.Stop();
    }

    [Fact]
    public async Task Without_a_spielerin_template_the_numbered_goal_playlist_is_used()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var heard = HeardAsync(listener, stop.Token);

        var runner = Build(port, templates: [new LedTemplate("tor", "start playlist -n \"STR_RA_{player.number00}\"")]);
        await runner.ShowPlayerOnLedAsync(new KeyContext("home", Home.Players[0], Event: KeyRunner.GoalEvent), stop.Token);

        Assert.Equal("start playlist -n \"STR_RA_07\"", await heard);
        listener.Stop();
    }

    [Theory]
    [InlineData("bestplayer")]
    [InlineData("penalty")]
    [InlineData("name")]
    [InlineData("3")]
    public async Task Every_occasion_but_a_goal_shows_the_plain_picture(string occasion)
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var heard = HeardAsync(listener, stop.Token);

        var runner = Build(port, templates:
        [
            new LedTemplate("tor", "start playlist -n \"STR_RA_{player.number00}\" -o"),
            new LedTemplate("einlauf", "start playlist -n \"STR_RA_EIN_{player.number00}\" -o"),
        ]);
        await runner.ShowPlayerOnLedAsync(new KeyContext("home", Home.Players[0], Event: occasion), stop.Token);

        Assert.Equal("start playlist -n \"STR_RA_EIN_07\" -o", await heard);
        listener.Stop();
    }

    [Fact]
    public async Task Without_an_einlauf_template_the_animation_of_the_key_stays()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;

        var runner = Build(port, templates:
        [
            new LedTemplate("tor", "start playlist -n \"STR_RA_{player.number00}\""),
            new LedTemplate("best-player", "start playlist -n \"STR_RA_BestPlayer\""),
        ]);
        await runner.ShowPlayerOnLedAsync(new KeyContext("home", Home.Players[0], Event: "bestplayer"), CancellationToken.None);

        Assert.False(listener.Pending());
        listener.Stop();
    }

    static Deck.Deck PanicDeck(int port, PayloadStore store, params LedTemplate[] templates)
    {
        var hall = Hall.Offline with
        {
            Id = "win4",
            Decks = [new DeckLayout("xl", "Streamdeck XL", 8, 4,
                [new DeckPage(DeckPage.HomeId, "Startseite", null, [])], PanicKey: 25, BackKey: 17)],
            Offered = new HallCapabilities(Vmix: false),
            Devices = new HallDevices(SednaHost: "127.0.0.1", SednaPort: port),
            LedTemplates = templates,
        };
        store.Apply(new AgentPayload(hall, Match, DateTimeOffset.Now, []));
        var states = new ShowStates(NullLogger<ShowStates>.Instance);
        var live = new LiveGame();
        var runner = new KeyRunner(store, live, states, new VmixLink(store, live, NullLogger<VmixLink>.Instance),
            new SednaLink(new AgentConfig(), store, NullLogger<SednaLink>.Instance), new MusicWatch(), NullLogger<KeyRunner>.Instance);
        return new Deck.Deck(store, live, states, runner, NullLogger<Deck.Deck>.Instance);
    }

    [Fact]
    public async Task Panic_clears_the_overlay_and_puts_the_game_back_on_the_wall()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var cleared = HeardAsync(listener, stop.Token);

        var deck = PanicDeck(port, new PayloadStore(NullLogger<PayloadStore>.Instance),
            new LedTemplate(KeyRunner.StopPlaylist, "stop playlist -o -fo 0.5"),
            new LedTemplate(Hall.FallbackScreen, "start playlist -n \"STR_Default_Game_NLA\""));

        await deck.PressAsync("xl", 25);

        Assert.Equal("stop playlist -o -fo 0.5", await cleared);
        Assert.Equal("start playlist -n \"STR_Default_Game_NLA\"", await HeardAsync(listener, stop.Token));
        listener.Stop();
    }

    [Fact]
    public async Task Panic_never_takes_the_clock_off_the_led_wall()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var first = HeardAsync(listener, stop.Token);
        var second = HeardAsync(listener, stop.Token);

        var deck = PanicDeck(port, new PayloadStore(NullLogger<PayloadStore>.Instance),
            new LedTemplate(KeyRunner.StopPlaylist, "stop playlist -o -fo 0.5"),
            new LedTemplate(Hall.FallbackScreen, "start playlist -n \"STR_Default_Game_NLA\""));

        await deck.PressAsync("xl", 25);

        foreach (var command in new[] { await first, await second })
            Assert.True(!command.StartsWith("stop playlist", StringComparison.OrdinalIgnoreCase) || command.Contains(" -o "),
                $"PANIC hat '{command}' geschickt und damit die Hauptebene gestoppt, auf der die Uhr läuft.");
        listener.Stop();
    }

    [Fact]
    public async Task Panic_without_a_game_template_leaves_the_main_layer_alone()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var cleared = HeardAsync(listener, stop.Token);

        var deck = PanicDeck(port, new PayloadStore(NullLogger<PayloadStore>.Instance),
            new LedTemplate(KeyRunner.StopPlaylist, "stop playlist -o -fo 0.5"));

        await deck.PressAsync("xl", 25);

        Assert.Equal("stop playlist -o -fo 0.5", await cleared);
        Assert.False(listener.Pending());
        listener.Stop();
    }

    [Fact]
    public async Task With_a_spielerin_template_every_occasion_uses_it()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var heard = HeardAsync(listener, stop.Token);

        var runner = Build(port);
        await runner.ShowPlayerOnLedAsync(new KeyContext("home", Home.Players[0], Event: "bestplayer"), stop.Token);

        Assert.Equal("start playlist -n \"Spielerin RA 7\" -o", await heard);
        listener.Stop();
    }

    [Fact]
    public async Task The_assist_uses_its_own_template_when_there_is_one()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var heard = HeardAsync(listener, stop.Token);

        var runner = Build(port, templates:
        [
            new LedTemplate("tor", "start playlist -n \"STR_RA_{player.number00}\""),
            new LedTemplate("assist", "start playlist -n \"STR_RA_AS_{player.number00}\""),
        ]);
        await runner.ShowAssistOnLedAsync(new KeyContext("home", Home.Players[0]), stop.Token);

        Assert.Equal("start playlist -n \"STR_RA_AS_07\"", await heard);
        listener.Stop();
    }

    [Fact]
    public async Task The_assist_shows_the_plain_picture_and_never_the_goal_animation()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var heard = HeardAsync(listener, stop.Token);

        var runner = Build(port, templates:
        [
            new LedTemplate("tor", "start playlist -n \"STR_RA_{player.number00}\" -o"),
            new LedTemplate("einlauf", "start playlist -n \"STR_RA_EIN_{player.number00}\" -o"),
        ]);
        await runner.ShowAssistOnLedAsync(new KeyContext("home", Home.Players[0], Event: "assist"), stop.Token);

        Assert.Equal("start playlist -n \"STR_RA_EIN_07\" -o", await heard);
        listener.Stop();
    }
}
