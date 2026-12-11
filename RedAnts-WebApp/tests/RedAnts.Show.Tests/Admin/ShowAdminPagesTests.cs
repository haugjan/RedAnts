using RedAnts.Show.Features.Admin;
using Xunit;

namespace RedAnts.Show.Tests.Admin;

public class ShowAdminPagesTests
{
    [Fact]
    public void Every_page_has_its_own_key()
    {
        Assert.Equal(ShowAdminPages.All.Count, ShowAdminPages.All.Select(p => p.Key).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(ShowAdminPages.All, page => Assert.Matches("^[a-z-]+$", page.Key));
    }

    [Fact]
    public void An_unknown_page_falls_back_to_the_halls()
    {
        Assert.Equal(ShowAdminPages.Home, ShowAdminPages.Resolve("gibt-es-nicht"));
        Assert.Equal(ShowAdminPages.Home, ShowAdminPages.Resolve(null));
        Assert.Equal("hallen", ShowAdminPages.Home.Key);
    }

    [Fact]
    public void Only_the_halls_and_the_control_room_are_shown_per_hall()
    {
        Assert.Equal(["hallen", "bedienung"], ShowAdminPages.All.Where(p => p.PerHall).Select(p => p.Key));
        Assert.Equal("bord", ShowAdminPages.Resolve("BORD").Key);
    }
}
