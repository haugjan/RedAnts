using Microsoft.Extensions.Logging.Abstractions;
using RedAnts.Show.Agent.Animations;
using RedAnts.Show.Agent.Cloud;

namespace RedAnts.Show.Agent.Tests;

// A clip that places no player, such as «Make some Noise», reaches the wall from a step instead
// of from a game event. Before this it had to be uploaded as a rendered film.
[Collection(AnimationFolder.Name)]
public class StandaloneClipTests
{
    static readonly Player Lea = new(12, "Lea Muster");

    static ClipCatalog Catalog(params StandaloneClipPayload[] standalone)
    {
        var store = new PayloadStore(NullLogger<PayloadStore>.Instance);
        var home = GameTeam.Empty with { ShortName = "RA", LongName = "Red Ants Winterthur", Players = [Lea] };
        store.Apply(new AgentPayload(
            Hall.Offline with { Id = "win4", TeamId = 1 },
            Game.None with { Id = "1", Home = home, Away = GameTeam.Empty },
            DateTimeOffset.Now,
            Animations: standalone.Length == 0 ? null : standalone));
        return new ClipCatalog(store,
            new RosterPictures(new AgentConfig(), store, NullLogger<RosterPictures>.Instance),
            new AnimationTemplates(new AgentConfig(), store, NullLogger<AnimationTemplates>.Instance));
    }

    [Fact]
    public void A_clip_the_cloud_offers_can_be_shown_by_its_name()
    {
        var job = Catalog(new StandaloneClipPayload("noise", "Make some Noise")).Standalone("noise");

        Assert.NotNull(job);
        Assert.Equal("noise", job.Clip);
    }

    [Fact]
    public void The_name_may_be_written_in_any_case()
    {
        Assert.NotNull(Catalog(new StandaloneClipPayload("noise", "Make some Noise")).Standalone("NOISE"));
    }

    [Theory]
    [InlineData("tor")]
    [InlineData("")]
    [InlineData("gibtsnicht")]
    public void A_clip_the_cloud_does_not_offer_stays_unknown(string id)
    {
        Assert.Null(Catalog(new StandaloneClipPayload("noise", "Make some Noise")).Standalone(id));
    }

    [Fact]
    public void Without_any_offer_nothing_resolves()
    {
        Assert.Null(Catalog().Standalone("noise"));
    }

    [Fact]
    public void The_builder_renders_them_ahead_like_every_other_clip()
    {
        var clips = Catalog(new StandaloneClipPayload("noise", "Make some Noise")).All();

        Assert.Contains(clips, job => job.Clip == "noise");
    }
}
