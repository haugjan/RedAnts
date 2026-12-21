using RedAnts.Show.Agent;

namespace RedAnts.Show.Agent.Tests;

public class BreakResumeTests
{
    [Fact]
    public void A_song_that_barely_started_waits_for_the_next_break()
    {
        var pause = BreakResume.Next(null, song: 3, played: 4.5, position: 22, left: 180);

        Assert.NotNull(pause);
        Assert.Equal(3, pause.Song);
        Assert.Equal(1, pause.Starts);
        Assert.Equal(21, pause.At);
    }

    [Fact]
    public void A_song_that_was_heard_is_done()
    {
        Assert.Null(BreakResume.Next(null, song: 3, played: 8, position: 26, left: 180));
        Assert.Null(BreakResume.Next(null, song: 3, played: 31, position: 49, left: 150));
    }

    [Fact]
    public void A_song_never_starts_a_third_time()
    {
        var first = BreakResume.Next(null, song: 3, played: 3, position: 20, left: 180);
        var second = BreakResume.Next(first, song: 3, played: 3, position: 23, left: 177);

        Assert.NotNull(first);
        Assert.Null(second);
    }

    [Fact]
    public void Another_song_counts_its_own_starts()
    {
        var held = new BreakPause(3, 1, 19);

        var pause = BreakResume.Next(held, song: 7, played: 3, position: 20, left: 180);

        Assert.NotNull(pause);
        Assert.Equal(7, pause.Song);
        Assert.Equal(1, pause.Starts);
    }

    [Fact]
    public void The_tail_of_a_song_is_not_worth_continuing()
    {
        Assert.Null(BreakResume.Next(null, song: 3, played: 3, position: 178, left: 6));
        Assert.NotNull(BreakResume.Next(null, song: 3, played: 3, position: 150, left: 15));
    }

    [Fact]
    public void An_unknown_length_does_not_block_the_continuation()
    {
        Assert.NotNull(BreakResume.Next(null, song: 3, played: 3, position: 20, left: 0));
    }

    [Fact]
    public void The_continuation_never_lands_before_the_start_of_the_file()
    {
        var pause = BreakResume.Next(null, song: 0, played: 0.4, position: 0.4, left: 200);

        Assert.NotNull(pause);
        Assert.Equal(0, pause.At);
    }
}
