using RedAnts.Show.Domain;
using RedAnts.Show.Infrastructure.Content;
using Xunit;

namespace RedAnts.Show.Tests.Infrastructure;

public class LedKindTests
{
    static string Screen(bool band, bool scoreboard) =>
        "live" + (band ? "-bande" : "") + (scoreboard ? "-scoreboard" : "-voll");

    [Fact]
    public void The_four_playlists_of_the_agents_picture_are_shipped()
    {
        var events = ShowDefaults.LedTemplates.Select(t => t.Event).ToList();

        foreach (var band in new[] { true, false })
            foreach (var scoreboard in new[] { true, false })
                Assert.Contains(Screen(band, scoreboard), events);
    }

    [Fact]
    public void The_default_picture_of_the_top_league_is_shipped() =>
        Assert.Contains(ShowDefaults.LedTemplates, t => t.Event == "spiel-nla" && t.Command.Contains("STR_Default_Game_NLA"));

    [Fact]
    public void What_the_hall_already_has_is_left_alone()
    {
        var own = new LedTemplate("live-voll", "start playlist -n \"Eigene\"");
        var show = new ShowSetup([], [own]);

        var filled = LedKindTopUp.Fill(show)!;

        Assert.Equal(own.Command, filled.Led.Single(t => t.Event == "live-voll").Command);
        Assert.Equal(ShowDefaults.LedTemplates.Count, filled.Led.Count);
    }

    [Fact]
    public void A_complete_setup_is_not_touched() =>
        Assert.Null(LedKindTopUp.Fill(new ShowSetup([], ShowDefaults.LedTemplates)));
}
