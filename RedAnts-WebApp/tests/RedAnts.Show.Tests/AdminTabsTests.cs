using System.Reflection;
using RedAnts.Show.Features.Admin;
using Xunit;

namespace RedAnts.Show.Tests;

public class AdminTabsTests
{
    // A tab the controller does not know falls back to «Hallen»: every tab of the admin page must be a known page.
    [Fact]
    public void Every_admin_tab_opens_its_own_page()
    {
        var field = typeof(ShowAdminPage).GetField("Tabs", BindingFlags.NonPublic | BindingFlags.Static)!;
        var tabs = ((string Key, string Label)[])field.GetValue(null)!;

        Assert.All(tabs, tab => Assert.Contains(tab.Key, ShowAdminController.Pages));
    }
}
