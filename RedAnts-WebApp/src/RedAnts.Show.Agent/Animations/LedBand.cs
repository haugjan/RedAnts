using RedAnts.Show.Agent.Cloud;

namespace RedAnts.Show.Agent.Animations;

// The LED band is the second surface of a hall and travels as its own NDI source, so the hall
// can place wall and band separately. It only sends while something is on it: with no source
// the hall falls back to its own loop, which is exactly what should run between the scenes.
public sealed class LedBand(
    AgentConfig config,
    PayloadStore payload,
    LedMediaFiles media,
    ILogger<LedBand> log) : IAsyncDisposable
{
    NdiOutput? _output;

    public bool Enabled => payload.Hall.Offers.Led;

    public string Source => config.NdiBandName;

    public bool Sending => _output is not null;

    public string? Showing { get; private set; }

    public async Task ShowAsync(LedMediumPayload medium, CancellationToken stop)
    {
        if (!Enabled) throw new InvalidOperationException("diese Halle bietet keine LED-Wand an");
        if (!medium.IsPicture) throw new InvalidOperationException($"«{medium.Name}» ist kein Bild; die Bande zeigt vorerst nur Bilder");
        var devices = payload.Hall.Devices;
        var file = await media.LocalAsync(medium, stop);
        var frame = await Task.Run(() => BandPicture.Of(file, devices.BandLength, devices.BandHeight, devices.BandStrips), stop);
        Open(devices.BandWidth, devices.BandSignalHeight);
        if (_output is not { } output) throw new InvalidOperationException("die NDI-Ausgabe für die Bande liess sich nicht öffnen");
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
        _output = NdiOutput.TryOpen(config.NdiMachine, config.NdiBandSource, width, signalHeight, log);
        if (_output is null) log.LogWarning("NDI für die Bande ist nicht verfügbar");
        else log.LogInformation("Die Bande sendet als NDI-Quelle {Source}", _output.SourceName);
    }

    public async ValueTask DisposeAsync() => await ClearAsync();
}
