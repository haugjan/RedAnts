using RedAnts.Show.Agent;
using RedAnts.Show.Agent.Animations;
using RedAnts.Show.Agent.Cloud;

namespace RedAnts.Show.Agent.Tests;

// The hall names the two overlays, because the same notebook travels between halls that name them
// differently: «Grafik (Output 1)» in the Stratos, «Grafik_Axa (Output 1)» in the AXA Arena. The
// agent's own setting is only what is left for a hall that carries no names yet.
public class NdiNameTests
{
    static readonly AgentConfig Config = new();

    [Fact]
    public void The_hall_decides_what_the_agent_calls_itself()
    {
        var hall = new HallDevices(NdiMachine: "Grafik", NdiSource: "Output 1", NdiBandSource: "Output 2");

        Assert.Equal("Grafik", NdiNames.Machine(hall, Config));
        Assert.Equal("Output 1", NdiNames.Wall(hall, Config));
        Assert.Equal("Output 2", NdiNames.Band(hall, Config));
    }

    [Fact]
    public void A_hall_that_names_nothing_keeps_what_the_agent_carries()
    {
        var hall = new HallDevices();

        Assert.Equal(AgentConfig.DefaultNdiMachine, NdiNames.Machine(hall, Config));
        Assert.Equal(AgentConfig.DefaultNdiSource, NdiNames.Wall(hall, Config));
        Assert.Equal(AgentConfig.DefaultNdiBandSource, NdiNames.Band(hall, Config));
    }

    [Fact]
    public void A_name_of_nothing_but_blanks_is_no_name()
    {
        var hall = new HallDevices(NdiMachine: "   ", NdiSource: " Output 1 ");

        Assert.Equal(AgentConfig.DefaultNdiMachine, NdiNames.Machine(hall, Config));
        Assert.Equal("Output 1", NdiNames.Wall(hall, Config));
    }
}
