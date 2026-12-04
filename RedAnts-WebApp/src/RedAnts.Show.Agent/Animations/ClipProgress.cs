namespace RedAnts.Show.Agent.Animations;

public sealed class ClipProgress(int urgent, int total)
{
    int _done;
    int _urgentDone;
    int _failed;

    public int Done => Volatile.Read(ref _done);

    public bool GameReady => Volatile.Read(ref _urgentDone) >= urgent;

    public void Finished(bool urgentJob, bool ok)
    {
        Interlocked.Increment(ref _done);
        if (urgentJob) Interlocked.Increment(ref _urgentDone);
        if (!ok) Interlocked.Increment(ref _failed);
    }

    public string Text(TimeSpan elapsed)
    {
        if (total == 0) return "Clips: Nachzügler werden erzeugt";
        var done = Done;
        var left = done == 0 ? TimeSpan.Zero : elapsed / done * (total - done);
        var minutes = Math.Ceiling(left.TotalMinutes);
        return GameReady
            ? $"Clips: Spiel bereit, {done} / {total}, noch ca. {minutes} min"
            : $"Clips: dringende {Volatile.Read(ref _urgentDone)} / {urgent}, danach {total - urgent} weitere";
    }

    public string Summary(TimeSpan elapsed)
    {
        var failed = Volatile.Read(ref _failed);
        if (total == 0) return "Clips: alle vorhanden";
        return failed > 0
            ? $"Clips: {total - failed} erzeugt, {failed} fehlgeschlagen"
            : $"Clips: {total} erzeugt in {Math.Ceiling(elapsed.TotalMinutes)} min";
    }
}
