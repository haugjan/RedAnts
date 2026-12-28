using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using RedAnts.Show.Agent.Cloud;
using RedAnts.Show.Agent.Deck;
using RedAnts.Show.Agent.Keys;
using RedAnts.Show.Agent.Led;
using RedAnts.Show.Agent.Light;
using RedAnts.Show.Agent.Music;
using RedAnts.Show.Agent.Vmix;

namespace RedAnts.Show.Agent.Tests;

public class LightTests
{
    static (KeyRunner Runner, ShowStates States, PayloadStore Store) Build(int port, bool light = true, string reset = "", string prefix = "")
    {
        var store = new PayloadStore(NullLogger<PayloadStore>.Instance);
        var hall = Hall.Offline with
        {
            Id = "stratos",
            Offered = new HallCapabilities(Sound: true, Clock: false, Vmix: false, Led: false, Light: light),
            Devices = new HallDevices(Ma3Host: "127.0.0.1", Ma3Port: port, Ma3Prefix: prefix, LightReset: reset),
        };
        store.Apply(new AgentPayload(hall, Game.None with { Id = "1" }, DateTimeOffset.Now, []));
        var live = new LiveGame();
        var states = new ShowStates(NullLogger<ShowStates>.Instance);
        var runner = new KeyRunner(store, live, states,
            new VmixLink(store, live, NullLogger<VmixLink>.Instance),
            new SednaLink(new AgentConfig(), store, NullLogger<SednaLink>.Instance), new MusicWatch(),
            NullLogger<KeyRunner>.Instance,
            light: new Ma3Link(new AgentConfig(), store, states, NullLogger<Ma3Link>.Instance));
        return (runner, states, store);
    }

    static (UdpClient Udp, int Port) Listen()
    {
        var udp = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        return (udp, ((IPEndPoint)udp.Client.LocalEndPoint!).Port);
    }

    static string Readable(byte[] packet) => Encoding.UTF8.GetString(packet).Replace('\0', '·');

    [Fact]
    public void A_command_travels_as_an_osc_string_message_to_cmd()
    {
        var packet = Ma3Link.Message("", "Go+ Sequence 1");

        Assert.Equal("/cmd····,s··Go+ Sequence 1··", Readable(packet));
        Assert.Equal(0, packet.Length % 4);
    }

    [Fact]
    public void The_prefix_goes_in_front_of_cmd()
    {
        Assert.StartsWith("/gma3/cmd", Readable(Ma3Link.Message("/gma3/", "Off Sequence 1")));
    }

    [Fact]
    public void A_text_of_exactly_four_bytes_still_ends_with_a_null()
    {
        Assert.Equal("Clea", Readable(Ma3Link.Message("", "Clea"))[12..16]);
        Assert.Equal(20, Ma3Link.Message("", "Clea").Length);
    }

    [Fact]
    public async Task A_light_step_sends_its_text_to_grandma3()
    {
        var (udp, port) = Listen();
        using (udp)
        {
            var (runner, states, _) = Build(port);
            using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(5));

            await runner.RunAsync([new KeyStep(LightActions.Command, Text: "Go+ Sequence \"Tor\"")], KeyContext.None, stop.Token);
            var heard = await udp.ReceiveAsync(stop.Token);

            Assert.Equal(Ma3Link.Message("", "Go+ Sequence \"Tor\""), heard.Buffer);
            Assert.Equal("an", states.Value(ShowStates.Light));
        }
    }

    [Fact]
    public async Task The_reset_step_sends_the_halls_base_light()
    {
        var (udp, port) = Listen();
        using (udp)
        {
            var (runner, states, _) = Build(port, reset: "Go+ Sequence \"Grundlicht\"");
            using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(5));

            await runner.RunAsync([new KeyStep(LightActions.Reset)], KeyContext.None, stop.Token);
            var heard = await udp.ReceiveAsync(stop.Token);

            Assert.Equal(Ma3Link.Message("", "Go+ Sequence \"Grundlicht\""), heard.Buffer);
            Assert.Equal("aus", states.Value(ShowStates.Light));
        }
    }

    [Fact]
    public async Task Panic_sends_the_base_light()
    {
        var (udp, port) = Listen();
        using (udp)
        {
            var (runner, states, store) = Build(port, reset: "Go+ Sequence \"Grundlicht\"");
            var deck = new Deck.Deck(store, new LiveGame(), states, runner, NullLogger<Deck.Deck>.Instance);
            using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(5));

            await deck.PanicAsync(CancellationToken.None);
            var heard = await udp.ReceiveAsync(stop.Token);

            Assert.Equal(Ma3Link.Message("", "Go+ Sequence \"Grundlicht\""), heard.Buffer);
        }
    }

    [Fact]
    public async Task Without_light_in_the_hall_nothing_is_sent()
    {
        var (udp, port) = Listen();
        using (udp)
        {
            var (runner, _, _) = Build(port, light: false);

            await runner.RunAsync([new KeyStep(LightActions.Command, Text: "Go+ Sequence 1")], KeyContext.None, CancellationToken.None);

            Assert.Equal(0, udp.Available);
        }
    }

    [Fact]
    public void A_light_key_is_offered_only_where_the_hall_has_light()
    {
        var step = new KeyStep(LightActions.Command, Text: "Go+ Sequence 1");

        Assert.True(DeckKeys.Runs(step, new HallCapabilities(Light: true)));
        Assert.False(DeckKeys.Runs(step, new HallCapabilities(Light: false)));
    }
}
