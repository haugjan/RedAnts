using System.Net;
using System.Net.Sockets;

namespace RedAnts.Show.Agent.Web;

public static class ClockListener
{
    public static string[] FreeUrls(string host, int port)
    {
        if (host is not "localhost")
            return IsFree(Address(host), port) ? [$"http://{host}:{port}"] : [];
        return (string[])[.. Candidates().Where(c => IsFree(c.Address, port)).Select(c => $"http://{c.Name}:{port}")];
    }

    static IEnumerable<(IPAddress Address, string Name)> Candidates() =>
        [(IPAddress.Loopback, "127.0.0.1"), (IPAddress.IPv6Loopback, "[::1]")];

    static IPAddress Address(string host) => IPAddress.TryParse(host, out var parsed) ? parsed : IPAddress.Any;

    public static bool IsFree(IPAddress address, int port)
    {
        if (address.AddressFamily is AddressFamily.InterNetworkV6 && !Socket.OSSupportsIPv6) return false;
        try
        {
            var listener = new TcpListener(address, port);
            listener.Start();
            listener.Stop();
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
    }

    public static void UseClockRoot(this WebApplication app, int port) =>
        app.Use(async (context, next) =>
        {
            if (context.Connection.LocalPort == port && context.Request.Path == "/")
            {
                context.Response.Redirect("/uhr");
                return;
            }
            await next();
        });
}
