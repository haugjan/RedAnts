using Microsoft.Extensions.Logging.Abstractions;
using RedAnts.Show.Agent.Cloud;
using RedAnts.Show.Agent.Led;

namespace RedAnts.Show.Agent.Tests;

// Probebetrieb: die Show laeuft ohne Halle. Der Agent schickt keinen Befehl mehr an sedna,
// behaelt aber seine NDI-Ausgabe, damit Wand und Bande anderswo abgegriffen werden koennen.
public class ProbeTests
{
    static PayloadStore Store(string sednaHost, bool led = true, bool animations = true)
    {
        var store = new PayloadStore(NullLogger<PayloadStore>.Instance);
        store.Apply(new AgentPayload(
            Hall.Offline with
            {
                Id = "win4",
                Offered = new HallCapabilities(Sound: true, Clock: false, Vmix: false, Led: led),
                Devices = new HallDevices(SednaHost: sednaHost, SednaPort: 27182),
                PlayerAnimations = animations,
            },
            Game.None,
            DateTimeOffset.Now,
            []));
        return store;
    }

    static SednaLink Link(PayloadStore store, bool probe) =>
        new(new AgentConfig(Rehearsal: probe), store, NullLogger<SednaLink>.Instance);

    [Fact]
    public async Task In_the_rehearsal_the_command_is_noted_instead_of_sent()
    {
        var link = Link(Store(""), probe: true);

        await link.SendAsync("start playlist -n \"Live\" -o", CancellationToken.None);

        Assert.True(link.Configured);
        Assert.True(link.Connected);
        Assert.Null(link.Fault);
        Assert.Equal("start playlist -n \"Live\" -o", link.LastCommand);
        Assert.Equal(AgentConfig.ProbeLabel, link.Target);
    }

    [Fact]
    public async Task Without_the_rehearsal_a_hall_without_a_wall_refuses()
    {
        var link = Link(Store(""), probe: false);

        Assert.False(link.Configured);
        var refused = await Assert.ThrowsAsync<InvalidOperationException>(
            () => link.SendAsync("start playlist", CancellationToken.None));
        Assert.Contains("sedna", refused.Message);
    }

    [Fact]
    public async Task A_hall_without_a_wall_at_all_stays_refused_in_the_rehearsal()
    {
        var link = Link(Store("127.0.0.1", led: false), probe: true);

        Assert.False(link.Configured);
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => link.SendAsync("start playlist", CancellationToken.None));
    }

    [Fact]
    public void Outside_the_rehearsal_the_target_is_the_hall_controller()
    {
        var link = Link(Store("172.20.1.49"), probe: false);

        Assert.Equal("172.20.1.49:27182", link.Target);
    }

    [Fact]
    public void The_switch_turns_the_rehearsal_on_and_off_again()
    {
        var off = new AgentConfig();

        Assert.False(off.Rehearsal);
        Assert.True(off.WithArgs(["--probe"]).Rehearsal);
        Assert.False(off.WithArgs(["--probe"]).WithArgs(["--keine-probe"]).Rehearsal);
    }

    [Fact]
    public void The_switch_survives_next_to_the_other_arguments()
    {
        var config = new AgentConfig().WithArgs(["--hall", "win4", "--probe", "--deck-port", "5151"]);

        Assert.True(config.Rehearsal);
        Assert.Equal("win4", config.HallId);
        Assert.Equal(5151, config.DeckPort);
    }
}
