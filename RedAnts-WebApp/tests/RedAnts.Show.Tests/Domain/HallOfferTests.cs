using RedAnts.Show.Domain;
using Xunit;

namespace RedAnts.Show.Tests.Domain;

public class HallOfferTests
{
    [Fact]
    public void The_break_music_switch_needs_a_match_clock()
    {
        Assert.True(SpecialKey.Offered(SpecialKey.AutoBreakMusic, sound: true, clock: true, vmix: false));
        Assert.False(SpecialKey.Offered(SpecialKey.AutoBreakMusic, sound: true, clock: false, vmix: false));
        Assert.False(SpecialKey.Offered(SpecialKey.AutoBreakMusic, sound: false, clock: true, vmix: false));
    }

    [Fact]
    public void An_insert_needs_vmix_and_the_music_control_needs_sound()
    {
        Assert.False(SpecialKey.Offered(SpecialKey.GoalHome, sound: true, clock: true, vmix: false));
        Assert.True(SpecialKey.Offered(SpecialKey.GoalHome, sound: false, clock: false, vmix: true));
        Assert.False(SpecialKey.Offered(SpecialKey.MusicFade, sound: false, clock: true, vmix: true));
        Assert.True(SpecialKey.Offered(SpecialKey.MusicFade, sound: true, clock: false, vmix: false));
    }
}
