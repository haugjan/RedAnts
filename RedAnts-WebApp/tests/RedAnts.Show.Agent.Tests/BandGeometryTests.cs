using RedAnts.Show.Agent.Cloud;

namespace RedAnts.Show.Agent.Tests;

// The band is delivered in the shape the hall's system expects, so the agent only has to know
// that shape: one segment wide, all segments tall.
public class BandGeometryTests
{
    [Theory]
    // Dreifachturnhalle: vier Segmente zu 2304 × 192. AXA Arena: sechs zu 960 × 90.
    [InlineData(2304, 192, 4, 9216, 768)]
    [InlineData(960, 90, 6, 5760, 540)]
    public void A_hall_knows_its_band_unrolled_and_as_it_travels(int width, int height, int strips, int length, int signal)
    {
        var devices = new HallDevices(BandWidth: width, BandHeight: height, BandStrips: strips);

        Assert.Equal(length, devices.BandLength);
        Assert.Equal(signal, devices.BandSignalHeight);
    }

    [Fact]
    public void A_hall_without_its_own_setting_keeps_the_Dreifachturnhalle_band()
    {
        var devices = new HallDevices();

        Assert.Equal((2304, 192, 4), (devices.BandWidth, devices.BandHeight, devices.BandStrips));
    }
}
