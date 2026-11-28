using RedAnts.Show.Domain;
using RedAnts.Show.Features.Board;
using Xunit;

namespace RedAnts.Show.Tests.Board;

public class BoardPreviewTests
{
    static readonly BoardFunctions All = new(true, true, true, true, true);

    static readonly Player Anna = new(23, "Anna Beispiel");
    static readonly Player Lea = new(7, "Lea Muster");

    static ButtonAction Steps(params KeyStep[] steps) => new(KeyKinds.Steps, Steps: steps);

    static ButtonAction Special(string special, params KeyStep[] steps) => new(KeyKinds.Special, Special: special, Steps: steps);

    static readonly ButtonAction GoalNow = Special(SpecialKey.GoalHome,
        new KeyStep(KeyActions.MusicPlay, "tor"), new KeyStep(KeyActions.LedStart, "led:tor-heim"));

    [Fact]
    public void The_first_goal_key_shows_the_goal_on_the_led_and_asks_for_the_scorer_of_the_livestream()
    {
        var (pressed, pick) = BoardPreview.Start.Press(GoalNow, All);

        Assert.Equal("tor-heim", pressed.Led);
        Assert.Null(pressed.Title);
        Assert.Equal(1, pressed.Home);
        Assert.Equal(PreviewPick.ScorerLive, pick?.Purpose);

        var (shown, next) = pressed.Choose(pick!, Anna);

        Assert.Equal("player_event", shown.Title?.Kind);
        Assert.Equal("Anna Beispiel", shown.Title?.Name);
        Assert.Equal("23", shown.Title?.Number);
        Assert.Null(next);
    }

    [Fact]
    public void The_speaker_key_puts_scorer_and_assist_on_the_led_and_suggests_the_first_scorer()
    {
        var (afterFirst, first) = BoardPreview.Start.Press(GoalNow, All);
        var (scored, _) = afterFirst.Choose(first!, Anna);

        var (pressed, pick) = scored.Press(Special(SpecialKey.GoalSpeakerHome), All);

        Assert.Equal(PreviewPick.ScorerLed, pick?.Purpose);
        Assert.Equal(Anna, pick?.Suggested);
        Assert.Equal("Eigentor", pick?.Without);

        var (scorer, assist) = pressed.Choose(pick!, Anna);

        Assert.Equal("tor", scorer.Led);
        Assert.Equal("23|Anna Beispiel", scorer.LedText);
        Assert.Equal(PreviewPick.AssistLed, assist?.Purpose);
        Assert.Equal("Kein Assist", assist?.Without);

        var (assisted, done) = scorer.Choose(assist!, Lea);

        Assert.Equal("assist", assisted.Led);
        Assert.Equal("7|Lea Muster", assisted.LedText);
        Assert.Null(done);
    }

    [Fact]
    public void An_own_goal_needs_no_assist()
    {
        var (pressed, pick) = BoardPreview.Start.Press(Special(SpecialKey.GoalSpeakerHome), All);

        var (shown, next) = pressed.Choose(pick!, null);

        Assert.Equal("|Eigentor", shown.LedText);
        Assert.Null(next);
    }

    [Fact]
    public void Without_assist_the_scorer_stays_on_the_led()
    {
        var (pressed, pick) = BoardPreview.Start.Press(Special(SpecialKey.GoalSpeakerHome), All);
        var (scorer, assist) = pressed.Choose(pick!, Anna);

        var (shown, _) = scorer.Choose(assist!, null);

        Assert.Equal("tor", shown.Led);
    }

    [Fact]
    public void A_guest_goal_shows_the_guest_scorer_on_the_guest_goal_screen()
    {
        var (pressed, pick) = BoardPreview.Start.Press(Special(SpecialKey.GoalSpeakerAway), All);

        var (shown, _) = pressed.Choose(pick!, Lea);

        Assert.Equal("tor-gast", shown.Led);
    }

    [Fact]
    public void A_penalty_goes_to_the_livestream_first_and_to_the_led_with_the_speaker()
    {
        var (pressed, pick) = BoardPreview.Start.Press(Special(SpecialKey.PenaltyAway, new KeyStep(KeyActions.MusicPlay, "strafe")), All);

        Assert.Equal(PreviewPick.PenaltyLive, pick?.Purpose);
        Assert.True(pick!.AsksPenalty);

        var (live, _) = pressed.Choose(pick with { Penalty = "10'" }, Lea);

        Assert.Equal("penalty", live.Title?.Kind);
        Assert.Equal("10'", live.Title?.Event);

        var (speaker, ledPick) = live.Press(Special(SpecialKey.PenaltySpeakerAway), All);

        Assert.Equal(Lea, ledPick?.Suggested);
        Assert.Equal("10'", ledPick?.Penalty);

        var (onLed, _) = speaker.Choose(ledPick!, Lea);

        Assert.Equal("strafe", onLed.Led);
        Assert.Equal("7|Lea Muster|10'", onLed.LedText);
    }

    [Fact]
    public void Starting_six_shows_each_chosen_player_and_hides_the_title_when_done()
    {
        var (pressed, pick) = BoardPreview.Start.Press(Special(SpecialKey.Starting6Home), All);

        Assert.True(pick!.Many);

        var (first, again) = pressed.Choose(pick, Anna);

        Assert.Equal("starting6", first.Title?.Kind);
        Assert.Equal("einlauf", first.Led);
        Assert.Equal(pick, again);
        Assert.Null(first.Finish(pick).Title);
    }

    [Fact]
    public void Starting_six_of_the_guests_shows_their_logo_and_asks_for_their_players()
    {
        var (pressed, pick) = BoardPreview.Start.Press(Special(SpecialKey.Starting6Away), All);

        Assert.Equal("gast", pressed.Led);
        Assert.Equal(PreviewPick.Starting6, pick?.Purpose);
    }

    [Fact]
    public void Best_player_asks_for_the_player()
    {
        var (pressed, pick) = BoardPreview.Start.Press(Special(SpecialKey.BestPlayerHome), All);

        var (shown, _) = pressed.Choose(pick!, Anna);

        Assert.Equal("bestplayer", shown.Title?.Kind);
    }

    [Fact]
    public void Without_the_player_function_no_player_is_asked()
    {
        var (_, pick) = BoardPreview.Start.Press(GoalNow, All with { Players = false });

        Assert.Null(pick);
    }

    [Fact]
    public void The_speaker_key_asks_nothing_when_the_led_wall_is_off()
    {
        var (_, pick) = BoardPreview.Start.Press(Special(SpecialKey.GoalSpeakerHome), All with { Led = false });

        Assert.Null(pick);
    }

    [Fact]
    public void The_speaker_key_needs_the_led_wall_not_the_livestream()
    {
        var uses = BoardFunctions.Uses(Special(SpecialKey.GoalSpeakerHome));

        Assert.Contains(BoardFunctions.LedId, uses);
        Assert.DoesNotContain(BoardFunctions.LivestreamId, uses);
    }

    [Fact]
    public void Led_steps_change_the_led_and_stop_goes_back_to_the_screen()
    {
        var (on, _) = BoardPreview.Start.Press(Steps(new KeyStep(KeyActions.LedStart, "led:intro")), All);
        var (off, _) = on.Press(Steps(new KeyStep(KeyActions.LedStop)), All);

        Assert.Equal("intro", on.Led);
        Assert.Null(off.Led);
    }

    [Fact]
    public void A_switched_off_function_leaves_its_screen_alone()
    {
        var (preview, _) = BoardPreview.Start.Press(Steps(
            new KeyStep(KeyActions.LedStart, "led:intro"),
            new KeyStep(KeyActions.VmixShow, "title:timeout", Side: "home")), All with { Led = false, Livestream = false });

        Assert.Null(preview.Led);
        Assert.Null(preview.Title);
    }

    [Fact]
    public void A_title_shows_until_the_wait_is_over()
    {
        var action = Steps(
            new KeyStep(KeyActions.VmixShow, "title:timeout", Side: "away"),
            new KeyStep(KeyActions.Wait, Ms: 5000),
            new KeyStep(KeyActions.VmixHide, "title:timeout"));

        var (shown, _) = BoardPreview.Start.Press(action, All);
        var phases = BoardPreview.Phases(action);
        var hidden = shown.Run(phases[1].Steps, All);

        Assert.Equal("timeout", shown.Title?.Kind);
        Assert.Equal("Gegner", shown.Title?.Info);
        Assert.Equal(5000, phases[1].Ms);
        Assert.Null(hidden.Title);
    }

    [Fact]
    public void The_clock_key_hides_only_the_livestream_scoreboard() =>
        Assert.False(BoardPreview.Start.Press(Special(SpecialKey.ClockToggle), All).Preview.Scoreboard);

    [Fact]
    public void Red_ants_are_always_the_left_side_even_when_they_play_away()
    {
        var game = new Game("1", GameSource.Manual, "", "", null, "",
            GameTeam.Empty(GameTeam.HomeColor) with { LongName = "UHC Gegnerinnen", Players = [new Player(4, "Gast")] },
            GameTeam.Empty(GameTeam.AwayColor) with { LongName = "Red Ants Rychenberg Winterthur", Players = [new Player(17, "Heim")] },
            "", "", "", "", DateTimeOffset.UnixEpoch);

        Assert.Equal("Red Ants Rychenberg Winterthur", PreviewTeams.From(game).Home);
        Assert.Equal("Heim", PreviewTeams.Team(game, "home").Players[0].Name);
    }

    [Theory]
    [InlineData("player_event", "number2")]
    [InlineData("starting6", "number1")]
    [InlineData("result", "card")]
    [InlineData("timeout", "lines2")]
    [InlineData("message", "lines1")]
    public void Each_title_uses_its_swiss_unihockey_template(string kind, string template) =>
        Assert.Equal(template, BoardPreview.TemplateOf(BoardPreview.Start.TitleOf(kind, "home")));
}
