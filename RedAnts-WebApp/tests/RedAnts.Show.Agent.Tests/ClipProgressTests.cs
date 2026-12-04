using RedAnts.Show.Agent.Animations;

namespace RedAnts.Show.Agent.Tests;

public class ClipProgressTests
{
    [Fact]
    public void The_urgent_clips_come_first_and_then_the_game_is_ready()
    {
        var progress = new ClipProgress(urgent: 2, total: 5);
        Assert.Equal("Clips: dringende 0 / 2, danach 3 weitere", progress.Text(TimeSpan.Zero));

        progress.Finished(urgentJob: true, ok: true);
        Assert.False(progress.GameReady);
        progress.Finished(urgentJob: true, ok: true);
        Assert.True(progress.GameReady);
        Assert.Equal("Clips: Spiel bereit, 2 / 5, noch ca. 3 min", progress.Text(TimeSpan.FromMinutes(2)));
    }

    [Fact]
    public void The_summary_counts_failures()
    {
        var progress = new ClipProgress(urgent: 0, total: 3);
        progress.Finished(false, true);
        progress.Finished(false, false);
        progress.Finished(false, true);
        Assert.Equal("Clips: 2 erzeugt, 1 fehlgeschlagen", progress.Summary(TimeSpan.FromMinutes(1)));
    }

    [Fact]
    public void A_batch_without_jobs_only_renders_rushed_clips()
    {
        var progress = new ClipProgress(0, 0);
        Assert.True(progress.GameReady);
        Assert.Equal("Clips: Nachzügler werden erzeugt", progress.Text(TimeSpan.Zero));
        Assert.Equal("Clips: alle vorhanden", progress.Summary(TimeSpan.Zero));
    }
}
