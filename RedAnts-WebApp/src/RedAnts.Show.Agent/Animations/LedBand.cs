using RedAnts.Show.Agent.Cloud;

namespace RedAnts.Show.Agent.Animations;

// The LED band is the second surface of a hall and travels as its own NDI source, so the hall
// can place wall and band separately. It only sends while something is on it: with no source
// the hall falls back to its own loop, which is exactly what should run between the scenes.
public sealed class LedBand(
    AgentConfig config,
    PayloadStore payload,
    LedMediaFiles media,
    BandClips cuts,
    ILogger<LedBand> log) : IAsyncDisposable
{
    NdiOutput? _output;

    public bool Enabled => payload.Hall.Offers.Led;

    public string Source => $"{NdiNames.Machine(payload.Hall.Devices, config)} ({NdiNames.Band(payload.Hall.Devices, config)})";

    public bool Sending => _output is not null;

    public string? Showing { get; private set; }

    // Material may come either way: unrolled as the long strip the hall sees, or already cut into
    // the stacked segments. Which one it is follows from the file's own measurements. A picture
    // is cut here and now; a clip was cut once when it arrived, because rearranging every frame
    // belongs before the match, not into the moment it plays.
    public async Task ShowAsync(LedMediumPayload medium, CancellationToken stop)
    {
        if (!Enabled) throw new InvalidOperationException("diese Halle bietet keine LED-Wand an");
        if (medium.IsHtml) throw new InvalidOperationException($"«{medium.Name}» ist eine Seite; die Bande zeigt Bilder und Clips");
        var devices = payload.Hall.Devices;
        var file = await media.LocalAsync(medium, stop);
        Open(devices.BandWidth, devices.BandSignalHeight);
        if (_output is not { } output) throw new InvalidOperationException("die NDI-Ausgabe für die Bande liess sich nicht öffnen");
        var unrolled = medium.Measures(devices.BandLength, devices.BandHeight);
        if (medium.IsClip)
        {
            if (unrolled) file = await cuts.CutAsync(medium, stop);
            await output.PrepareAsync(file, stop);
            Showing = medium.Name;
            _ = Task.Run(async () =>
            {
                try { await output.PlayAsync(file, CancellationToken.None); }
                catch (Exception e) { log.LogWarning("Bandenclip {Name} brach ab: {Message}", medium.Name, e.Message); }
            });
            return;
        }
        var frame = await Task.Run(() => BandPicture.Of(file, devices.BandWidth, devices.BandSignalHeight, unrolled, devices.BandStrips), stop);
        output.ShowStill(frame);
        Showing = medium.Name;
    }

    // Nothing on the band means no signal at all, so the hall shows its own loop again.
    public async Task ClearAsync()
    {
        Showing = null;
        if (_output is { } old) { _output = null; await old.DisposeAsync(); }
    }

    void Open(int width, int signalHeight)
    {
        if (_output is { } running && running.SignalWidth == width && running.SignalHeight == signalHeight) return;
        if (_output is { } old) { _output = null; old.DisposeAsync().AsTask().GetAwaiter().GetResult(); }
        var devices = payload.Hall.Devices;
        _output = NdiOutput.TryOpen(NdiNames.Machine(devices, config), NdiNames.Band(devices, config), width, signalHeight, log);
        if (_output is null) log.LogWarning("NDI für die Bande ist nicht verfügbar");
        else log.LogInformation("Die Bande sendet als NDI-Quelle {Source}", _output.SourceName);
    }

    public async ValueTask DisposeAsync() => await ClearAsync();
}
