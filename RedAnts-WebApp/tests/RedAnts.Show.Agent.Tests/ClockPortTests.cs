using System.Net;
using System.Net.Sockets;
using RedAnts.Show.Agent.Web;

namespace RedAnts.Show.Agent.Tests;

// The match clock gets a second address so the hall can open it without a port number. «localhost»
// stands for two addresses, and Kestrel binds both: a check that only asked IPv4 let the agent
// start on a port whose IPv6 half was taken (WSL holds [::1]:80), the bind threw, and the whole
// board died on the way out of the hall chooser. The port is worth keeping, so each family is
// asked on its own and only the free ones are bound.
public class ClockPortTests
{
    static TcpListener Hold(IPAddress address, out int port)
    {
        var listener = new TcpListener(address, 0);
        listener.Start();
        port = ((IPEndPoint)listener.LocalEndpoint).Port;
        return listener;
    }

    [Fact]
    public void A_free_port_is_offered_on_both_loopback_addresses()
    {
        using var probe = Hold(IPAddress.Loopback, out var port);
        probe.Stop();

        var urls = ClockListener.FreeUrls("localhost", port);

        Assert.Contains($"http://127.0.0.1:{port}", urls);
        if (Socket.OSSupportsIPv6) Assert.Contains($"http://[::1]:{port}", urls);
    }

    // The one that matters: whatever is handed to Kestrel has to bind, or the host dies on start.
    // Which family a taken port blocks differs per system, so the test asks the addresses instead
    // of assuming them.
    [Fact]
    public void Nothing_is_offered_that_could_not_be_bound()
    {
        if (!Socket.OSSupportsIPv6) return;
        var taken = Hold(IPAddress.IPv6Loopback, out var port);
        try
        {
            var urls = ClockListener.FreeUrls("localhost", port);

            Assert.DoesNotContain($"http://[::1]:{port}", urls);
            foreach (var url in urls)
            {
                var address = url.Contains("[::1]") ? IPAddress.IPv6Loopback : IPAddress.Loopback;
                Assert.True(ClockListener.IsFree(address, port), $"{url} liess sich doch nicht binden");
            }
        }
        finally { taken.Stop(); }
    }

    [Fact]
    public void A_port_taken_everywhere_is_left_alone()
    {
        var four = Hold(IPAddress.Loopback, out var port);
        TcpListener? six = null;
        try
        {
            if (Socket.OSSupportsIPv6)
            {
                six = new TcpListener(IPAddress.IPv6Loopback, port);
                try { six.Start(); }
                catch (SocketException) { six = null; }
            }

            var urls = ClockListener.FreeUrls("localhost", port);

            Assert.DoesNotContain($"http://127.0.0.1:{port}", urls);
            if (six is not null) Assert.Empty(urls);
        }
        finally { four.Stop(); six?.Stop(); }
    }
}
