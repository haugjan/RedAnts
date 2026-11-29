using RedAnts.Show.Domain;
using RedAnts.Show.Features.Agents;
using RedAnts.Show.Features.Board;
using Xunit;

namespace RedAnts.Show.Tests.Board;

public class LedClipPreviewTests
{
    static readonly BoardFunctions All = new(true, true, true, true, true);

    static readonly Player Anna = new(23, "Anna Beispiel");

    static ButtonAction Special(string special) => new(KeyKinds.Special, Special: special, Steps: []);

    [Fact]
    public void The_scorer_on_the_led_plays_the_goal_clip_and_a_guest_scorer_the_goal_against()
    {
        var (home, homePick) = BoardPreview.Start.Press(Special(SpecialKey.GoalSpeakerHome), All);
        var (away, awayPick) = BoardPreview.Start.Press(Special(SpecialKey.GoalSpeakerAway), All);

        Assert.Equal(new LedClip(LedClip.Goal, "", "home", Anna), home.Choose(homePick!, Anna).Preview.Clip);
        Assert.Equal(new LedClip(LedClip.GoalAgainst, "", "away", Anna), away.Choose(awayPick!, Anna).Preview.Clip);
    }

    [Fact]
    public void A_penalty_on_the_led_plays_the_clip_of_its_length_and_an_own_goal_plays_none()
    {
        var (pressed, pick) = BoardPreview.Start.Press(Special(SpecialKey.PenaltySpeakerAway), All);

        var (shown, _) = pressed.Choose(pick! with { Penalty = "Spieldauer", LengthChosen = true }, Anna);
        Assert.Equal(new LedClip(LedClip.PenaltyAway, "match", "away", Anna), shown.Clip);

        var (goal, goalPick) = BoardPreview.Start.Press(Special(SpecialKey.GoalSpeakerHome), All);
        Assert.Null(goal.Choose(goalPick!, null).Preview.Clip);
    }

    [Fact]
    public void A_later_led_template_replaces_the_clip()
    {
        var (pressed, pick) = BoardPreview.Start.Press(Special(SpecialKey.BestPlayerHome), All);
        var (best, _) = pressed.Choose(pick!, Anna);

        var next = best.Run([new KeyStep(KeyActions.LedStart, "led:pause")], All);

        Assert.NotNull(best.Clip);
        Assert.Null(next.Clip);
        Assert.Equal("pause", next.Led);
    }

    [Fact]
    public void The_clip_job_takes_photo_sponsors_and_name_from_the_roster_like_the_agent()
    {
        var roster = new RosterPayload([
            new RosterClubPayload("1", "Red Ants Rychenberg Winterthur", "/media/ra.png", true, [
                new RosterPlayerPayload("a", "Anna", "Béispiel", "23", "/media/anna.png", ["/media/s1.png", "/media/s2.png", "/media/s3.png", "/media/s4.png"], null)]),
            new RosterClubPayload("2", "Kloten-Dietlikon Jets", "/media/jets.png", false, [
                new RosterPlayerPayload("b", "Nina", "Hoffmann", "15", "/media/nina.png", ["/media/x.png"], null)]),
        ]);
        var jobs = new LedClipJobs(roster, null, new PreviewTeams("Red Ants", "Jets", "RAW", "KDJ"));

        var home = jobs.Job(new LedClip(LedClip.Goal, "", "home", new Player(23, "Anna Beispiel")));
        var away = jobs.Job(new LedClip(LedClip.PenaltyAway, "2", "away", new Player(15, "Nina Hoffmann")));

        Assert.Equal(("Anna", "Béispiel", "23", "/media/anna.png", 3, "Red Ants Rychenberg Winterthur", (string?)null),
            (home.First, home.Last, home.Number, home.Photo, home.Sponsors.Count, home.Club, home.Logo));
        Assert.Equal(("Nina", "/media/nina.png", 0, "Kloten-Dietlikon Jets", "/media/jets.png"),
            (away.First, away.Photo, away.Sponsors.Count, away.Club, away.Logo));
        Assert.StartsWith(LedClipJobs.Page + "#", jobs.Url(new LedClip(LedClip.Goal, "", "home", Anna)));
    }
}
