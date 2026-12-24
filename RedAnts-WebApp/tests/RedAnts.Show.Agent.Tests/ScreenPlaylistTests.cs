using RedAnts.Show.Agent.Animations;

namespace RedAnts.Show.Agent.Tests;

// Die Halle hat vier Playlists: Screen allein oder Screen mit Bande, jeweils mit oder ohne
// eingeblendetes Scoreboard. Welche gilt, sagt die Vorlage mit ihrer Höhe.
public class ScreenPlaylistTests
{
    [Theory]
    [InlineData(false, false, "live-scoreboard")]
    [InlineData(false, true, "live-voll")]
    [InlineData(true, false, "live-bande-scoreboard")]
    [InlineData(true, true, "live-bande-voll")]
    public void Each_combination_has_its_own_template(bool band, bool full, string name)
    {
        Assert.Equal(name, ScreenPlaylists.Name(band, full));
    }

    [Fact]
    public void A_template_says_how_high_its_wall_is()
    {
        Assert.Equal(768, ScreenPlaylists.HeightOf("""<meta name="height" content="768">"""));
        Assert.Equal(576, ScreenPlaylists.HeightOf("""<META NAME="height"  CONTENT="576">"""));
    }

    // Eine Vorlage ohne Angabe ist die kleine: so verhält sich alles Alte wie bisher.
    [Theory]
    [InlineData("<html><head><title>Tor</title></head>")]
    [InlineData("""<meta name="height" content="">""")]
    [InlineData("")]
    public void Without_an_answer_it_is_the_wall_with_the_scoreboard(string html)
    {
        Assert.Equal(ScreenPlaylists.WallHeight, ScreenPlaylists.HeightOf(html));
    }
}
