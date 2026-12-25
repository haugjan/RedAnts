namespace RedAnts.Show.Agent.Music;

// Der Agent spielt die Musik nicht, das Bord tut es. Es meldet aber, was gerade läuft, und
// meldet den leeren Namen, wenn nichts mehr läuft. Damit kann ein Ablauf auf das Ende eines
// Stücks warten, statt eine Dauer einzutippen, die beim nächsten Song nicht mehr stimmt.
//
// Wartet niemand, kostet das nichts: der Zustand ist ein Name und eine Aufgabe, die beim
// nächsten Ende fertig wird.
public sealed class MusicWatch
{
    readonly object _gate = new();
    TaskCompletionSource _idle = Fresh();

    public string Playing { get; private set; } = "";

    public bool Busy => Playing.Length > 0;

    public void Note(string label)
    {
        TaskCompletionSource? wecken = null;
        lock (_gate)
        {
            Playing = label ?? "";
            if (Playing.Length == 0) { wecken = _idle; _idle = Fresh(); }
        }
        wecken?.TrySetResult();
    }

    // Wartet, bis nichts mehr läuft. Läuft schon nichts, ist sie sofort zurück. Die Schranke
    // ist da, damit ein Ablauf nicht ewig steht, wenn das Bord sich nie meldet.
    public async Task IdleAsync(TimeSpan cap, CancellationToken stop)
    {
        Task warten;
        lock (_gate)
        {
            if (!Busy) return;
            warten = _idle.Task;
        }
        try { await warten.WaitAsync(cap, stop); }
        catch (TimeoutException) { }
    }

    static TaskCompletionSource Fresh() => new(TaskCreationOptions.RunContinuationsAsynchronously);
}
