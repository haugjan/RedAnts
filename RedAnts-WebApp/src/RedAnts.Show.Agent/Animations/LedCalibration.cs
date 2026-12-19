using RedAnts.Show.Agent.Cloud;

namespace RedAnts.Show.Agent.Animations;

// Measuring a hall means trying signal sizes until the wall shows the picture whole. The size is
// fixed when an NDI sender opens, so every new size closes the sender and opens a fresh one, and
// the animations hand the NDI name over for as long as the measuring lasts.
public sealed class LedCalibration(AgentConfig config, LedAnimator animator, ILogger<LedCalibration> log) : IAsyncDisposable
{
    NdiOutput? _output;

    public LedTest? Running { get; private set; }

    public string Machine(LedTest test) => test.Machine is { Length: > 0 } chosen ? chosen : config.NdiMachine;

    public string Source(LedTest test) => test.Source is { Length: > 0 } chosen ? chosen : config.NdiSource;

    public async Task ShowAsync(LedTest wanted)
    {
        var test = wanted.Sane();
        if (Running is null) await animator.ReleaseAsync();
        if (_output is null || _output.SignalWidth != test.SentWidth || _output.SignalHeight != test.SentHeight
            || Running is null || Source(Running) != Source(test) || Machine(Running) != Machine(test))
        {
            await CloseAsync();
            _output = NdiOutput.TryOpen(Machine(test), Source(test), test.SentWidth, test.SentHeight, log)
                      ?? throw new InvalidOperationException("NDI lässt sich nicht öffnen, das Testbild bleibt aus.");
            log.LogInformation("Testbild sendet als {Source}: {What}", _output.SourceName, test.Describe);
        }
        Running = test;
        _output.ShowStill(await Task.Run(() => LedTestPattern.Frame(test)));
    }

    // Back to the hall's own format, so the next goal looks the way it should.
    public async Task StopAsync()
    {
        if (Running is null) return;
        Running = null;
        await CloseAsync();
        animator.TakeBack();
    }

    async Task CloseAsync()
    {
        if (_output is { } old) { _output = null; await old.DisposeAsync(); }
    }

    public async ValueTask DisposeAsync() => await CloseAsync();
}
