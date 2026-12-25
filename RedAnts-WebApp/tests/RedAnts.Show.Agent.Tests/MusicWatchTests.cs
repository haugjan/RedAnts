using RedAnts.Show.Agent.Music;

namespace RedAnts.Show.Agent.Tests;

// Der Agent spielt die Musik nicht, das Bord tut es und meldet, was läuft. Darauf kann ein
// Ablauf warten, statt eine Dauer zu tragen, die beim nächsten Song nicht mehr stimmt.
public class MusicWatchTests
{
    [Fact]
    public async Task Without_music_the_wait_is_already_over()
    {
        var watch = new MusicWatch();

        await watch.IdleAsync(TimeSpan.FromMilliseconds(50), CancellationToken.None);

        Assert.False(watch.Busy);
    }

    [Fact]
    public async Task The_wait_ends_when_the_board_reports_silence()
    {
        var watch = new MusicWatch();
        watch.Note("Torbeschwörung");
        Assert.True(watch.Busy);

        var warten = watch.IdleAsync(TimeSpan.FromSeconds(5), CancellationToken.None);
        Assert.False(warten.IsCompleted);

        watch.Note("");
        await warten;

        Assert.False(watch.Busy);
    }

    // Ein neues Stück loest den Wartenden nicht ab: gewartet wird auf Stille, nicht auf Wechsel.
    [Fact]
    public async Task A_second_piece_does_not_end_the_wait()
    {
        var watch = new MusicWatch();
        watch.Note("Erstes");
        var warten = watch.IdleAsync(TimeSpan.FromSeconds(5), CancellationToken.None);

        watch.Note("Zweites");
        await Task.Delay(30);
        Assert.False(warten.IsCompleted);

        watch.Note("");
        await warten;
    }

    // Meldet sich das Bord nie, steht der Ablauf nicht ewig.
    [Fact]
    public async Task A_board_that_never_answers_does_not_hold_the_run()
    {
        var watch = new MusicWatch();
        watch.Note("Endlos");

        await watch.IdleAsync(TimeSpan.FromMilliseconds(80), CancellationToken.None);

        Assert.True(watch.Busy);
    }
}
