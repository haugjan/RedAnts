using Microsoft.Extensions.Logging.Abstractions;
using RedAnts.Show.Agent.Animations;
using RedAnts.Show.Agent.Cloud;

namespace RedAnts.Show.Agent.Tests;

[Collection(AnimationFolder.Name)]
public class ClipResolutionTests
{
    static readonly Player Lea = new(12, "Lea Muster");

    static ClipCatalog Catalog(HallDevices devices)
    {
        var store = new PayloadStore(NullLogger<PayloadStore>.Instance);
        var home = GameTeam.Empty with { ShortName = "RA", LongName = "Red Ants Winterthur", Players = [Lea] };
        var hall = Hall.Offline with { Id = "win4", Devices = devices };
        store.Apply(new AgentPayload(hall, Game.None with { Id = "1", Home = home, Away = GameTeam.Empty }, DateTimeOffset.Now, []));
        return new ClipCatalog(store, new RosterPictures(new AgentConfig(), store, NullLogger<RosterPictures>.Instance), new AnimationTemplates(new AgentConfig(), store, NullLogger<AnimationTemplates>.Instance));
    }

    [Fact]
    public void A_different_hall_resolution_renders_to_a_different_cache_key()
    {
        var win4 = Catalog(new HallDevices()).For("home", Lea, "goal", "")!;
        var otherHall = Catalog(new HallDevices(LedWidth: 1280, LedHeight: 720)).For("home", Lea, "goal", "")!;

        Assert.NotEqual(win4.Key, otherHall.Key);
    }

    [Fact]
    public void The_same_hall_resolution_renders_to_the_same_cache_key()
    {
        var first = Catalog(new HallDevices()).For("home", Lea, "goal", "")!;
        var second = Catalog(new HallDevices()).For("home", Lea, "goal", "")!;

        Assert.Equal(first.Key, second.Key);
    }

    [Fact]
    public void A_hall_without_its_own_setting_keeps_the_WIN4_resolution()
    {
        var devices = new HallDevices();

        Assert.Equal((1920, 996, 1080), (devices.LedWidth, devices.LedHeight, devices.LedSignalHeight));
    }
}
