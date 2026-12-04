using Microsoft.Extensions.Logging.Abstractions;
using RedAnts.Show.Agent.Animations;
using RedAnts.Show.Agent.Cloud;

namespace RedAnts.Show.Agent.Tests;

public class AnimationTemplatesTests
{
    [Fact]
    public void Synced_templates_take_the_version_over_the_built_in_ones()
    {
        var templates = new AnimationTemplates(new AgentConfig(), new PayloadStore(NullLogger<PayloadStore>.Instance), NullLogger<AnimationTemplates>.Instance);
        var before = templates.Version;
        Directory.CreateDirectory(AnimationTemplates.Folder);
        var file = Path.Combine(AnimationTemplates.Folder, "clips.js");
        try
        {
            File.WriteAllText(file, "synced();\n");
            var synced = new AnimationTemplates(new AgentConfig(), new PayloadStore(NullLogger<PayloadStore>.Instance), NullLogger<AnimationTemplates>.Instance);

            Assert.True(synced.Synced);
            Assert.Equal(AnimationTemplates.VersionOf(AnimationTemplates.Folder), synced.Version);
            Assert.NotEqual(before, synced.Version);
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Theory]
    [InlineData("clips.js", true)]
    [InlineData("render.html", true)]
    [InlineData("animation.css", true)]
    [InlineData("poppins.woff2", false)]
    [InlineData("../clips.js", false)]
    [InlineData("sub/clips.js", false)]
    public void Only_plain_html_js_and_css_names_are_templates(string name, bool template)
    {
        Assert.Equal(template, AnimationTemplates.IsTemplate(name));
    }
}
