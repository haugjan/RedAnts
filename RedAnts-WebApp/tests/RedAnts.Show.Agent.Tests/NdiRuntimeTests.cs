using RedAnts.Show.Agent.Animations;

namespace RedAnts.Show.Agent.Tests;

// The NDI runtime lands in a different folder depending on which package was installed. Looking
// in one place only left the regie notebook, which carries the Tools package, without any NDI
// sender at all: the wall and the band stayed empty and the agent only said the runtime was
// missing. Both layouts have to be found.
public class NdiRuntimeTests
{
    static string[] Searched() => NdiLibrary.RuntimeDirectories().ToArray();

    [Theory]
    [InlineData(@"NDI 6 Runtime\v6")]
    [InlineData(@"NDI 6 Tools\Runtime")]
    public void Both_layouts_of_the_installation_are_searched(string folder)
    {
        Assert.Contains(Searched(), path => path.EndsWith(folder, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void A_set_environment_variable_comes_first()
    {
        var own = Path.Combine(Path.GetTempPath(), "ndi-eigener-ort");
        Environment.SetEnvironmentVariable("NDI_RUNTIME_DIR_V6", own);
        try { Assert.Equal(own, Searched().First()); }
        finally { Environment.SetEnvironmentVariable("NDI_RUNTIME_DIR_V6", null); }
    }

    [Fact]
    public void An_empty_environment_variable_is_no_place_to_look()
    {
        Environment.SetEnvironmentVariable("NDI_RUNTIME_DIR_V6", "");
        try { Assert.DoesNotContain("", Searched()); }
        finally { Environment.SetEnvironmentVariable("NDI_RUNTIME_DIR_V6", null); }
    }

    [Fact]
    public void Every_place_is_named_once()
    {
        var searched = Searched();

        Assert.Equal(searched.Length, searched.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }
}
