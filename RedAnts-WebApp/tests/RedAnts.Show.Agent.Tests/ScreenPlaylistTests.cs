using RedAnts.Show.Agent.Animations;
using RedAnts.Show.Agent.Cloud;

namespace RedAnts.Show.Agent.Tests;

// Welche Playlist die Halle öffnet, sagt die Animation: ob die Bande mitläuft und ob das
// Scoreboard eingeblendet bleibt. Geraten wird nichts.
public class ScreenPlaylistTests
{
    static readonly HallDevices Stratos = new(
        LedWidth: 1024, LedHeight: 576, LedSignalHeight: 576,
        BandWidth: 2304, BandHeight: 192, BandStrips: 4);

    [Theory]
    [InlineData(false, true, "live-scoreboard")]
    [InlineData(false, false, "live-voll")]
    [InlineData(true, true, "live-bande-scoreboard")]
    [InlineData(true, false, "live-bande-voll")]
    public void Each_combination_has_its_own_template(bool band, bool scoreboard, string name)
    {
        Assert.Equal(name, ScreenPlaylists.Name(band, scoreboard));
    }

    [Fact]
    public void The_canvas_carries_the_screen_and_the_band_below_it()
    {
        Assert.Equal((2304, 1344), ScreenPlaylists.Canvas(Stratos));
    }
}
