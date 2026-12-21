using RedAnts.Domain;
using RedAnts.Show.Domain;
using Xunit;

namespace RedAnts.Show.Tests.LedMedia;

// The band belongs to the wall: a content on the wall names the medium the band carries
// meanwhile, and a content without one leaves the band to the hall's own loop.
public class BandPairTests
{
    static readonly LedMediaLibrary Library = new(
        [
            new LedMedium("werbung", "Werbefilm", LedMediaKinds.Clip, "a"),
            new LedMedium("logos", "Sponsorenlogos", LedMediaKinds.Picture, "b"),
            new LedMedium("tor-bande", "Tor Bande", LedMediaKinds.Clip, "c"),
        ],
        [new BandPair("werbung", "logos"), new BandPair("tor", "tor-bande")]);

    [Theory]
    [InlineData("werbung", "logos")]
    [InlineData("tor", "tor-bande")]
    [InlineData("WERBUNG", "logos")]
    public void A_wall_content_names_the_band_that_runs_with_it(string wall, string band)
    {
        Assert.Equal(band, Library.BandFor(wall));
    }

    [Theory]
    [InlineData("logos")]
    [InlineData("assist")]
    [InlineData("")]
    [InlineData(null)]
    public void A_wall_content_without_a_band_leaves_it_to_the_hall(string? wall)
    {
        Assert.Null(Library.BandFor(wall));
    }

    [Fact]
    public void A_pairing_whose_band_is_gone_is_refused()
    {
        var broken = Library with { Pairs = [new BandPair("werbung", "gibtsnicht")] };

        var fault = Assert.Throws<ValidationException>(() => broken.Validated());
        Assert.Contains("gibtsnicht", fault.Message);
    }

    [Fact]
    public void One_wall_content_cannot_have_two_bands()
    {
        var twice = Library with { Pairs = [new BandPair("werbung", "logos"), new BandPair("Werbung", "tor-bande")] };

        Assert.Throws<ValidationException>(() => twice.Validated());
    }

    [Fact]
    public void A_library_without_pairings_stays_empty_rather_than_carrying_an_empty_list()
    {
        var bare = (Library with { Pairs = [] }).Validated();

        Assert.Null(bare.Pairs);
        Assert.Empty(bare.Combined);
    }
}
