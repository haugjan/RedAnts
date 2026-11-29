using RedAnts.Show.Agent.Animations;

namespace RedAnts.Show.Agent.Tests;

public class ClipKindsTests
{
    [Fact]
    public void Home_players_get_goal_assist_four_penalties_six_and_best_player()
    {
        var clips = ClipKinds.For(home: true).ToList();

        Assert.Equal(9, clips.Count);
        Assert.Contains((ClipKinds.SquadHome, ""), clips);
        Assert.Contains((ClipKinds.Goal, ""), clips);
        Assert.Contains((ClipKinds.Assist, ""), clips);
        Assert.Contains((ClipKinds.PenaltyHome, "match"), clips);
    }

    [Fact]
    public void Guests_get_the_goal_against_and_no_assist()
    {
        var clips = ClipKinds.For(home: false).ToList();

        Assert.Equal(8, clips.Count);
        Assert.Contains((ClipKinds.SquadAway, ""), clips);
        Assert.Contains((ClipKinds.GoalAgainst, ""), clips);
        Assert.DoesNotContain(clips, clip => clip.Clip == ClipKinds.Assist);
    }

    [Theory]
    [InlineData("goal", true, "", ClipKinds.Goal, "")]
    [InlineData("goal", false, "", ClipKinds.GoalAgainst, "")]
    [InlineData("penalty", true, "22", ClipKinds.PenaltyHome, "22")]
    [InlineData("penalty", false, "", ClipKinds.PenaltyAway, "2")]
    [InlineData("bestplayer", false, "", ClipKinds.BestAway, "")]
    [InlineData("3", true, "", ClipKinds.SixHome, "")]
    [InlineData("kader", false, "", ClipKinds.SquadAway, "")]
    public void An_occasion_picks_its_clip(string occasion, bool home, string penalty, string clip, string expectedPenalty)
    {
        Assert.Equal((clip, expectedPenalty), ClipKinds.Of(occasion, home, penalty));
    }

    [Theory]
    [InlineData("einlauf", true)]
    [InlineData("assist", false)]
    public void Occasions_without_an_animation_keep_the_old_way(string occasion, bool home)
    {
        Assert.Null(ClipKinds.Of(occasion, home, ""));
    }
}
