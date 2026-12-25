using Microsoft.Extensions.Logging.Abstractions;
using RedAnts.Show.Agent.Animations;
using RedAnts.Show.Agent.Cloud;

namespace RedAnts.Show.Agent.Tests;

[Collection(AnimationFolder.Name)]
public class AnimationTemplatesTests
{
    [Fact]
    public void Synced_templates_take_the_version_over_the_built_in_ones_and_tell_which_clips_exist()
    {
        var templates = new AnimationTemplates(new AgentConfig(), new PayloadStore(NullLogger<PayloadStore>.Instance), NullLogger<AnimationTemplates>.Instance);
        var before = templates.Version;
        Directory.CreateDirectory(AnimationTemplates.Folder);
        var runtime = Path.Combine(AnimationTemplates.Folder, "runtime.js");
        var tor = Path.Combine(AnimationTemplates.Folder, "tor.html");
        try
        {
            File.WriteAllText(runtime, "synced();\n");
            File.WriteAllText(tor, "<title>Tor</title>\n");
            var synced = new AnimationTemplates(new AgentConfig(), new PayloadStore(NullLogger<PayloadStore>.Instance), NullLogger<AnimationTemplates>.Instance);

            Assert.True(synced.Synced);
            Assert.Equal(AnimationTemplates.VersionOf(AnimationTemplates.Folder), synced.Version);
            Assert.NotEqual(before, synced.Version);
            Assert.Equal(AnimationTemplates.VersionOf(AnimationTemplates.Folder, "tor"), synced.VersionFor("tor"));
            Assert.True(synced.Exists("tor"));
            Assert.False(synced.Exists("assist"));
        }
        finally
        {
            File.Delete(runtime);
            File.Delete(tor);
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
