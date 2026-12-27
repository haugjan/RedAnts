using Microsoft.Extensions.Logging.Abstractions;
using RedAnts.Show.Agent.Animations;
using RedAnts.Show.Agent.Cloud;

namespace RedAnts.Show.Agent.Tests;

[Collection(AnimationFolder.Name)]
public class ClipDefaultPictureTests
{
    static readonly Player Lea = new(12, "Lea Muster");

    static ClipCatalog Catalog(GameTeam away)
    {
        var store = new PayloadStore(NullLogger<PayloadStore>.Instance);
        var home = GameTeam.Empty with { ShortName = "RA", LongName = "Red Ants Winterthur", Players = [Lea] };
        store.Apply(new AgentPayload(Hall.Offline with { Id = "win4" }, Game.None with { Id = "1", Home = home, Away = away }, DateTimeOffset.Now, []));
        return new ClipCatalog(store, new RosterPictures(new AgentConfig(), store, NullLogger<RosterPictures>.Instance), new AnimationTemplates(new AgentConfig(), store, NullLogger<AnimationTemplates>.Instance));
    }

    [Fact]
    public void A_home_player_without_a_portrait_shows_the_club_logo_with_her_name_and_number()
    {
        var job = Catalog(GameTeam.Empty with { ShortName = "GEG" }).For("home", Lea, "goal", "")!;

        Assert.Equal(ClipCatalog.HomeIcon, job.Photo);
        Assert.Equal((12, "Lea", "Muster"), (job.Number, job.FirstName, job.LastName));
    }

    [Fact]
    public void A_guest_without_a_roster_logo_gets_the_logo_of_her_club()
    {
        var guest = new Player(5, "Gast Fünf");
        var away = GameTeam.Empty with { TeamId = 432516, ShortName = "CHU", LongName = "Floorball Chur United", Players = [guest] };

        var job = Catalog(away).For("away", guest, "penalty", "2")!;

        Assert.Equal("team-chur.png", job.Logo);
        // Ohne Foto steht das Zeichen des Vereins an seiner Stelle: eine leere Flaeche waere
        // schlimmer, und bei den Gaesten fehlen die Fotos oefter als bei uns.
        Assert.Equal("team-chur.png", job.Photo);
    }
}
