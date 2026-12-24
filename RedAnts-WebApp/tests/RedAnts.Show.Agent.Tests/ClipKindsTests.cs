using RedAnts.Show.Agent.Animations;

namespace RedAnts.Show.Agent.Tests;

public class ClipKindsTests
{
    [Fact]
    public void Only_goalies_get_the_big_save_and_goals_come_before_long_penalties()
    {
        Assert.DoesNotContain((ClipKinds.BigSave, ""), ClipKinds.For(home: true, goalie: false));
        Assert.Contains((ClipKinds.BigSave, ""), ClipKinds.For(home: true, goalie: true));
        Assert.True(ClipKinds.Priority(ClipKinds.Goal, "") < ClipKinds.Priority(ClipKinds.PenaltyHome, "10"));
        Assert.Equal(ClipKinds.Priority(ClipKinds.Goal, ""), ClipKinds.Priority(ClipKinds.PenaltyAway, ClipKinds.DefaultPenalty));
    }
    // Was je Spielerin gerendert wird, ist immer die Fassung mit ihr darauf. Die Fassung
    // ohne Spielerin gehoert der Mannschaft und wird einmal gerendert, nicht einundzwanzigmal.
    [Fact]
    public void Home_players_get_their_own_goal_assist_four_penalties_six_best_player_squad_and_big_save()
    {
        var clips = ClipKinds.For(home: true).ToList();

        Assert.Equal(11, clips.Count);
        Assert.Contains((ClipKinds.SquadHome, ""), clips);
        Assert.Contains((ClipKinds.Advert, ""), clips);
        Assert.Contains((ClipKinds.BigSave, ""), clips);
        Assert.Contains((ClipKinds.GoalHome, ""), clips);
        Assert.Contains((ClipKinds.Assist, ""), clips);
        Assert.Contains((ClipKinds.PenaltyHome, "match"), clips);
        Assert.DoesNotContain(clips, clip => clip.Clip == ClipKinds.Goal);
    }

    [Fact]
    public void Guests_get_the_goal_against_and_their_own_assist()
    {
        var clips = ClipKinds.For(home: false).ToList();

        Assert.Equal(9, clips.Count);
        Assert.Contains((ClipKinds.SquadAway, ""), clips);
        Assert.Contains((ClipKinds.GoalAgainst, ""), clips);
        Assert.Contains((ClipKinds.AssistAway, ""), clips);
        Assert.DoesNotContain(clips, clip => clip.Clip == ClipKinds.Assist);
    }

    [Theory]
    [InlineData("goal", true, "", ClipKinds.GoalHome, "")]
    [InlineData("assist", false, "", ClipKinds.AssistAway, "")]
    [InlineData("goal", false, "", ClipKinds.GoalAgainst, "")]
    [InlineData("penalty", true, "22", ClipKinds.PenaltyHome, "22")]
    [InlineData("penalty", false, "", ClipKinds.PenaltyAway, "2")]
    [InlineData("bestplayer", false, "", ClipKinds.BestAway, "")]
    [InlineData("3", true, "", ClipKinds.SixHome, "")]
    [InlineData("kader", false, "", ClipKinds.SquadAway, "")]
    [InlineData("bigsave", true, "", ClipKinds.BigSave, "")]
    [InlineData("owngoal", true, "", ClipKinds.OwnGoal, "")]
    public void An_occasion_picks_its_clip(string occasion, bool home, string penalty, string clip, string expectedPenalty)
    {
        Assert.Equal((clip, expectedPenalty), ClipKinds.Of(occasion, home, penalty));
    }

    [Theory]
    [InlineData("einlauf", true)]
    [InlineData("bigsave", false)]
    [InlineData("owngoal", false)]
    public void Occasions_without_an_animation_keep_the_old_way(string occasion, bool home)
    {
        Assert.Null(ClipKinds.Of(occasion, home, ""));
    }

    // Zwei Tasten je Anlass. Die erste zeigt niemanden: beim Tor die Vorlage «Tor», bei einer
    // Strafe das, was aus ihr folgt. Unsere Strafe ist ihr Powerplay und umgekehrt.
    [Theory]
    [InlineData("goal", true, ClipKinds.Goal)]
    [InlineData("goal", false, ClipKinds.GoalAgainst)]
    [InlineData("penalty", true, ClipKinds.Boxplay)]
    [InlineData("penalty", false, ClipKinds.Powerplay)]
    public void The_first_key_of_a_pair_shows_nobody(string occasion, bool home, string clip)
    {
        Assert.Equal((clip, ""), ClipKinds.Of(occasion, home, ClipKinds.DefaultPenalty, team: true));
    }

    [Fact]
    public void The_clips_without_a_player_belong_to_the_team_and_are_rendered_once()
    {
        Assert.Equal([ClipKinds.Goal, ClipKinds.OwnGoal, ClipKinds.Boxplay], ClipKinds.ForTeam(home: true));
        Assert.Equal([ClipKinds.Powerplay], ClipKinds.ForTeam(home: false));
        Assert.DoesNotContain(ClipKinds.For(home: false), clip => clip.Clip == ClipKinds.BigSave);
    }
}
