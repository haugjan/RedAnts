using RedAnts.Show.Agent.Animations;

namespace RedAnts.Show.Agent.Tests;

public class ClipTimingTests
{
    [Fact]
    public void Half_the_frames_are_captured_and_each_is_written_twice()
    {
        Assert.Equal(2, ClipTiming.Repeat);
        Assert.Equal(126, ClipTiming.Shots(5000));
        Assert.Equal(300, ClipTiming.Frames(5000));
    }

    [Fact]
    public void The_last_shot_is_the_final_frame_of_the_animation()
    {
        var shots = ClipTiming.Shots(4321);
        Assert.Equal(4321, ClipTiming.At(shots - 1, 4321));
        Assert.Equal(4320, ClipTiming.At(shots - 2, 4321));
        Assert.Equal(0, ClipTiming.At(0, 4321));
    }

    [Theory]
    [InlineData(10)]
    [InlineData(1000)]
    [InlineData(4321)]
    [InlineData(12000)]
    public void A_clip_holds_its_final_frame_for_one_second(double duration)
    {
        Assert.True(ClipTiming.Frames(duration) >= ClipTiming.Shots(duration) * ClipTiming.Repeat);
        Assert.Equal(Math.Ceiling((duration + 1000) / 20), ClipTiming.Frames(duration));
    }

    [Fact]
    public void A_short_clip_no_longer_pads_to_nine_seconds()
    {
        Assert.Equal(100, ClipTiming.Frames(1000));
    }
}
