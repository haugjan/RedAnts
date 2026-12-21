using RedAnts.Show.Domain;
using Xunit;

namespace RedAnts.Show.Tests.Halls;

// The four halls are fixed and carry their measurements from the factsheets. A hall that is
// already set up keeps everything it was set up with; only its name and its two surfaces follow.
public class HallProfileTests
{
    [Fact]
    public void There_are_exactly_the_four_halls_the_club_plays_in()
    {
        Assert.Equal(["win4", "axa", "oberseen", "rennweg-ipad"], HallProfiles.All.Select(p => p.Id));
        Assert.Equal(["WIN4 Stratos", "WIN4 AXA Arena", "Oberseen", "Rennweg"], HallProfiles.All.Select(p => p.Name));
    }

    [Fact]
    public void Only_the_two_WIN4_halls_have_an_LED_wall()
    {
        Assert.True(HallProfiles.Stratos.Offers.Led);
        Assert.True(HallProfiles.Axa.Offers.Led);
        Assert.False(HallProfiles.Oberseen.Offers.Led);
        Assert.False(HallProfiles.Rennweg.Offers.Led);
    }

    [Theory]
    [InlineData("win4", 1024, 576, 2304, 192, 4)]
    [InlineData("axa", 1280, 628, 960, 90, 6)]
    public void Each_WIN4_hall_carries_the_measurements_of_its_factsheet(
        string id, int wide, int tall, int segment, int strip, int strips)
    {
        var measures = HallProfiles.Of(id)!.Measures;

        Assert.Equal((wide, tall), (measures.LedWidth, measures.LedHeight));
        Assert.Equal((segment, strip, strips), (measures.BandWidth, measures.BandHeight, measures.BandStrips));
    }

    [Fact]
    public void An_existing_hall_keeps_its_key_its_decks_and_its_devices()
    {
        var stored = Hall.Create("win4", "WIN4") with
        {
            BreakMusicId = "pausenmusik",
            Devices = new HallDevices(VmixHost: "127.0.0.1", SednaHost: "127.0.0.1", ClockPort: 50086, LedWidth: 1920, LedHeight: 996),
        };

        var led = HallProfiles.Stratos.Applied(stored);

        Assert.Equal(stored.AgentKey, led.AgentKey);
        Assert.Equal("pausenmusik", led.BreakMusicId);
        Assert.Equal("127.0.0.1", led.Devices.VmixHost);
        Assert.Equal(50086, led.Devices.ClockPort);
        Assert.Equal("WIN4 Stratos", led.Name);
        Assert.Equal((1024, 576), (led.Devices.LedWidth, led.Devices.LedHeight));
    }

    [Fact]
    public void A_hall_that_is_created_starts_with_its_own_key_and_its_offer()
    {
        var created = HallProfiles.Axa.Created();

        Assert.Equal("axa", created.Id);
        Assert.NotEmpty(created.AgentKey);
        Assert.True(created.Offers.Led);
        Assert.True(created.PlayerAnimations);
        Assert.Equal(960, created.Devices.BandWidth);
    }

    [Theory]
    [InlineData("win4", "Grafik", "Output 1", "Output 2")]
    [InlineData("axa", "Grafik_Axa", "Output 1", "Output 2")]
    public void Each_WIN4_hall_knows_the_names_its_overlays_listen_for(string id, string machine, string wall, string band)
    {
        var measures = HallProfiles.Of(id)!.Measures;

        Assert.Equal((machine, wall, band), (measures.NdiMachine, measures.NdiSource, measures.NdiBandSource));
    }

    [Fact]
    public void A_hall_without_NDI_names_gets_the_ones_from_the_code()
    {
        var named = HallProfiles.Stratos.Applied(Hall.Create("win4", "WIN4"));

        Assert.Equal("Grafik", named.Devices.NdiMachine);
        Assert.Equal("Output 2", named.Devices.NdiBandSource);
    }

    [Fact]
    public void A_name_entered_in_the_admin_survives_the_next_boot()
    {
        var edited = HallProfiles.Stratos.Applied(Hall.Create("win4", "WIN4")) with { };
        edited = edited with { Devices = edited.Devices with { NdiMachine = "Grafik2", NdiSource = "Output 3" } };

        var again = HallProfiles.Stratos.Applied(edited);

        Assert.Equal("Grafik2", again.Devices.NdiMachine);
        Assert.Equal("Output 3", again.Devices.NdiSource);
        Assert.Equal("Output 2", again.Devices.NdiBandSource);
    }

    [Fact]
    public void Applying_a_profile_twice_changes_nothing_the_second_time()
    {
        var once = HallProfiles.Stratos.Applied(Hall.Create("win4", "WIN4"));

        Assert.Equal(once, HallProfiles.Stratos.Applied(once));
    }
}
