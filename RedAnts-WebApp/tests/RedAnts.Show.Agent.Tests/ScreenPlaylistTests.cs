using RedAnts.Show.Agent.Animations;
using RedAnts.Show.Agent.Cloud;

namespace RedAnts.Show.Agent.Tests;

// Die Halle bekommt ein einziges Bild mit Screen und Bande darin. Welche Playlist sie dafür
// öffnet, hängt nur noch daran, ob das Scoreboard eingeblendet bleibt.
public class ScreenPlaylistTests
{
    static readonly HallDevices Stratos = new(
        LedWidth: 1024, LedHeight: 576, LedSignalHeight: 576,
        BandWidth: 2304, BandHeight: 192, BandStrips: 4);

    [Theory]
    [InlineData(false, "live-bande-scoreboard")]
    [InlineData(true, "live-bande-voll")]
    public void Each_screen_size_has_its_own_template(bool full, string name)
    {
        Assert.Equal(name, ScreenPlaylists.Name(full));
    }

    [Fact]
    public void The_canvas_carries_the_screen_and_the_band_below_it()
    {
        Assert.Equal((2304, 1344), ScreenPlaylists.Canvas(Stratos));
    }

    // 1344 ist der Screen mit eingeblendetem Scoreboard, 1536 der Vollbild-Screen, beide
    // mit den 768 Zeilen der Bande darunter.
    [Theory]
    [InlineData(1344, false)]
    [InlineData(1536, true)]
    public void The_height_of_the_clip_says_which_one_it_is(int height, bool full)
    {
        Assert.Equal(full, ScreenPlaylists.IsFull(height, Stratos));
    }

    // Ein Clip, den es noch nicht gibt, meldet keine Höhe. Dann gilt die kleine Fassung:
    // sie passt in beide Fenster, die grosse nicht.
    [Fact]
    public void Without_a_clip_it_is_the_smaller_one()
    {
        Assert.False(ScreenPlaylists.IsFull(0, Stratos));
        Assert.Equal("live-bande-scoreboard", ScreenPlaylists.Name(ScreenPlaylists.IsFull(0, Stratos)));
    }
}
