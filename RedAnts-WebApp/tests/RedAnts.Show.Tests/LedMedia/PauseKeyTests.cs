using RedAnts.Show.Domain;
using RedAnts.Show.Features.Music;
using RedAnts.Show.Infrastructure.Content;
using Xunit;

namespace RedAnts.Show.Tests.LedMedia;

public class PauseKeyTests
{
    private static LedMediaLibrary Library(params string[] names) =>
        new(names.Select(name => new LedMedium(ButtonIds.Slug(name) + "-x", name, LedMediaKinds.Picture, "k-" + name)).ToList());

    private static readonly string[] AllNames = ["LIDL", "Gastro", "Gewinnspiel", "Update", "Kempa", "Ochsner", "Cup Spiel Wizard"];

    private static readonly IReadOnlyList<MusicItem> Music =
        [new("m1", "Pausenmusik", "Pause", 12, true), new("m2", "Intro", "", 1, false), new("m3", "Gastro Werbung", "Pause", 1, false)];

    [Fact]
    public void The_pause_key_plays_the_three_clips_with_their_lengths_and_then_the_loop()
    {
        var board = TabBoard.Empty with { Buttons = [] };

        var filled = PauseKeyTopUp.Fill(board, Library(AllNames), Music);

        var key = Assert.Single(filled!.Buttons);
        Assert.Equal(PauseKeyTopUp.Label, key.Label);
        var steps = key.Action.Sequence;
        Assert.Equal(
        [
            (KeyActions.LedMedium, "medium:lidl-x"),
            (KeyActions.Wait, null),
            (KeyActions.LedMedium, "medium:gastro-x"),
            (KeyActions.MusicPlay, "m3"),
            (KeyActions.Wait, null),
            (KeyActions.LedMedium, "medium:gewinnspiel-x"),
            (KeyActions.Wait, null),
            (KeyActions.LedLoop, "schleife:update-x,kempa-x,ochsner-x"),
            (KeyActions.MusicPlay, "m1"),
        ], steps.Select(step => (step.Action, step.Target)));
        Assert.Equal([15000, 63000, 66000], steps.Where(s => s.Action == KeyActions.Wait).Select(s => s.Ms));
        Assert.Equal(KeyActions.LoopHoldMs, steps.Single(s => s.Action == KeyActions.LedLoop).Ms);
        key.Action.Validated(key.Label);
    }

    [Fact]
    public void Without_all_media_the_key_waits_instead_of_pointing_at_nothing() =>
        Assert.Null(PauseKeyTopUp.Fill(TabBoard.Empty with { Buttons = [] }, Library("LIDL", "Gastro"), Music));

    [Fact]
    public void The_break_music_is_also_found_inside_its_folder()
    {
        IReadOnlyList<MusicItem> inFolder = [new("m9", "Mix", "Pausenmusik", 20, true)];

        var filled = PauseKeyTopUp.Fill(TabBoard.Empty with { Buttons = [] }, Library(AllNames), inFolder);

        Assert.Equal("m9", filled!.Buttons[0].Action.Sequence.Single(s => s.Action == KeyActions.MusicPlay).Target);
    }

    [Fact]
    public void Without_the_break_music_the_key_still_runs_the_wall()
    {
        var filled = PauseKeyTopUp.Fill(TabBoard.Empty with { Buttons = [] }, Library(AllNames), []);

        Assert.DoesNotContain(filled!.Buttons[0].Action.Sequence, step => step.Action == KeyActions.MusicPlay);
    }

    [Fact]
    public void A_key_that_is_already_there_is_left_alone()
    {
        var board = TabBoard.Empty with
        {
            Buttons = [new BoardButton("pausenablauf", PauseKeyTopUp.Label, "#7a0b0f", new ButtonAction(KeyKinds.Steps, Steps: []))],
        };

        Assert.Null(PauseKeyTopUp.Fill(board, Library(AllNames), Music));
    }
}
