using RedAnts.Show.Agent.Music;

namespace RedAnts.Show.Agent.Tests;

public class MusicWatchTests
{
    [Fact]
    public async Task Nothing_running_means_no_wait()
    {
        var watch = new MusicWatch();

        await watch.IdleAsync(TimeSpan.FromMilliseconds(50), CancellationToken.None);
    }

    // Der Agent merkt sich das Stück im Moment, in dem er es bestellt. Erst die Meldung des
    // Bords, dass nichts mehr läuft, beendet das Warten.
    [Fact]
    public async Task A_run_waits_until_the_board_says_it_is_quiet()
    {
        var watch = new MusicWatch();
        watch.Note("Pausenmusik");
        Assert.True(watch.Busy);

        var waiting = watch.IdleAsync(TimeSpan.FromSeconds(5), CancellationToken.None);
        Assert.False(waiting.IsCompleted);

        watch.Note("");
        await waiting;
        Assert.False(watch.Busy);
    }

    [Fact]
    public async Task A_board_that_never_answers_does_not_hold_the_run_forever()
    {
        var watch = new MusicWatch();
        watch.Note("Pausenmusik");

        await watch.IdleAsync(TimeSpan.FromMilliseconds(200), CancellationToken.None);

        Assert.True(watch.Busy);
    }
}
