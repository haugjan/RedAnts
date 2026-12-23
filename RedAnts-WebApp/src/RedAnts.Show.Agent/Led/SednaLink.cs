using System.Net.Sockets;
using System.Text;
using RedAnts.Show.Agent.Cloud;

namespace RedAnts.Show.Agent.Led;

public sealed class SednaLink(AgentConfig config, PayloadStore payload, ILogger<SednaLink> log)
{
    static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(2);

    // Im Probebetrieb gibt es keine Wand, auf die geschaltet werden koennte. Der Befehl wird
    // nur noch aufgeschrieben; das Bild verlaesst den Agenten so oder so als NDI-Quelle.
    public bool Silent => config.Rehearsal;

    public bool Configured => payload.Hall.Offers.Led && (Silent || payload.Hall.Devices.SednaHost.Length > 0);

    public bool Connected { get; private set; }

    public string? Fault { get; private set; }

    public string? LastCommand { get; private set; }

    public string Target => Silent
        ? AgentConfig.ProbeLabel
        : payload.Hall.Devices.SednaHost.Length > 0
            ? $"{payload.Hall.Devices.SednaHost}:{payload.Hall.Devices.SednaPort}"
            : "";

    public async Task SendAsync(string command, CancellationToken stop)
    {
        var devices = payload.Hall.Devices;
        if (!payload.Hall.Offers.Led) throw new InvalidOperationException("Die LED-Wand ist für diese Halle nicht aktiviert");
        if (Silent)
        {
            Connected = true;
            Fault = null;
            LastCommand = command;
            log.LogInformation("LED ({Mode}, nicht gesendet): {Command}", AgentConfig.ProbeLabel, command);
            return;
        }
        if (devices.SednaHost.Length == 0) throw new InvalidOperationException("Keine LED-Wand (sedna) konfiguriert");

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stop);
        timeout.CancelAfter(ConnectTimeout);
        try
        {
            using var client = new TcpClient { NoDelay = true };
            await client.ConnectAsync(devices.SednaHost, devices.SednaPort, timeout.Token);
            await using var stream = client.GetStream();
            await stream.WriteAsync(Encoding.UTF8.GetBytes(command + "\n"), timeout.Token);
            await stream.FlushAsync(timeout.Token);
            Connected = true;
            Fault = null;
            LastCommand = command;
            log.LogInformation("LED: {Command}", command);
        }
        catch (Exception e) when (e is SocketException or IOException or OperationCanceledException && !stop.IsCancellationRequested)
        {
            Connected = false;
            Fault = e.Message;
            throw new InvalidOperationException($"sedna {devices.SednaHost}:{devices.SednaPort} nicht erreichbar: {e.Message}", e);
        }
    }
}
