using System.Net.Sockets;
using System.Text;
using RedAnts.Show.Agent.Cloud;

namespace RedAnts.Show.Agent.Light;

// grandMA3 nimmt ueber OSC jeden Befehl seiner Kommandozeile an: die Adresse /cmd mit dem
// Befehl als Text. In grandMA3 muss dafuer unter Menu - In & Out - OSC "Enable Input" an sein
// und in der Zeile mit Port und Praefix "Receive Command" auf Yes stehen. UDP meldet nichts
// zurueck; ob ein Befehl ankam, zeigt nur der System Monitor von grandMA3.
public sealed class Ma3Link(AgentConfig config, PayloadStore payload, ShowStates states, ILogger<Ma3Link> log)
{
    public bool Silent => config.Rehearsal;

    public bool Configured => payload.Hall.Offers.Light && (Silent || payload.Hall.Devices.Ma3Host.Length > 0);

    public bool Sent { get; private set; }

    public string? Fault { get; private set; }

    public string? LastCommand { get; private set; }

    public string Target => Silent
        ? AgentConfig.ProbeLabel
        : payload.Hall.Devices.Ma3Host.Length > 0
            ? $"{payload.Hall.Devices.Ma3Host}:{payload.Hall.Devices.Ma3Port}"
            : "";

    // Fuehrt einen Licht-Schritt einer Taste aus und sagt, ob etwas hinausging.
    public async Task<bool> RunAsync(string action, string text, CancellationToken stop)
    {
        if (action == LightActions.Reset) return await ResetAsync(stop);
        if (!payload.Hall.Offers.Light) return false;
        if (text.Trim() is not { Length: > 0 } command)
        {
            log.LogWarning("Lichtbefehl ohne Text");
            return false;
        }
        await SendAsync(command, stop);
        states.Set(ShowStates.Light, "an", command);
        return true;
    }

    // Das Grundlicht der Halle, gepflegt unter Halle - Lichtshow. Ohne Eintrag bleibt das Licht,
    // wie es ist: ein erfundener Befehl koennte eine Sequenz treffen, die jemand anders meint.
    public async Task<bool> ResetAsync(CancellationToken stop)
    {
        if (!payload.Hall.Offers.Light) return false;
        if (payload.Hall.Devices.LightReset is not { Length: > 0 } reset)
        {
            log.LogWarning("Kein Grundlicht-Befehl für diese Halle eingestellt");
            return false;
        }
        await SendAsync(reset, stop);
        states.Set(ShowStates.Light, "aus", "Grundlicht");
        return true;
    }

    public async Task SendAsync(string command, CancellationToken stop)
    {
        var devices = payload.Hall.Devices;
        if (!payload.Hall.Offers.Light) throw new InvalidOperationException("Das Licht ist für diese Halle nicht aktiviert");
        if (Silent)
        {
            Remember(command);
            log.LogInformation("Licht ({Mode}, nicht gesendet): {Command}", AgentConfig.ProbeLabel, command);
            return;
        }
        if (devices.Ma3Host.Length == 0) throw new InvalidOperationException("Kein grandMA3 konfiguriert");

        try
        {
            using var udp = new UdpClient();
            await udp.SendAsync(Message(devices.Ma3Prefix, command), devices.Ma3Host, devices.Ma3Port, stop);
            Remember(command);
            log.LogInformation("Licht: {Command}", command);
        }
        catch (Exception e) when (e is SocketException or IOException)
        {
            Sent = false;
            Fault = e.Message;
            throw new InvalidOperationException($"grandMA3 {devices.Ma3Host}:{devices.Ma3Port} nicht erreichbar: {e.Message}", e);
        }
    }

    void Remember(string command)
    {
        Sent = true;
        Fault = null;
        LastCommand = command;
    }

    public static byte[] Message(string prefix, string command)
    {
        var address = prefix.Trim('/') is { Length: > 0 } p ? $"/{p}/cmd" : "/cmd";
        return [.. Padded(address), .. Padded(",s"), .. Padded(command)];
    }

    // OSC-Strings enden mit mindestens einer Null und sind auf ein Vielfaches von vier Bytes aufgefuellt.
    static byte[] Padded(string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        var padded = new byte[(bytes.Length / 4 + 1) * 4];
        bytes.CopyTo(padded, 0);
        return padded;
    }
}
