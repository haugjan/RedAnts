using RedAnts.Show.Agent.Animations;
using Xunit;

namespace RedAnts.Show.Agent.Tests;

public class TemplateVersionTests
{
    [Fact]
    public void Line_endings_and_compressed_copies_do_not_change_the_template_version()
    {
        var windows = Folder(("clips.js", "a();\r\nb();\r\n"), ("render.html", "<p>\r\n"));
        var linux = Folder(("clips.js", "a();\nb();\n"), ("render.html", "<p>\n"), ("clips.js.br", "\u0001\u0002"), ("clips.js.gz", "\u0003"));

        Assert.Equal(AnimationTemplates.VersionOf(windows), AnimationTemplates.VersionOf(linux));
    }

    [Fact]
    public void A_changed_template_changes_the_template_version()
    {
        var before = Folder(("clips.js", "a();\n"));
        var after = Folder(("clips.js", "b();\n"));

        Assert.NotEqual(AnimationTemplates.VersionOf(before), AnimationTemplates.VersionOf(after));
    }

    [Fact]
    public void The_version_is_the_one_the_backoffice_computes_for_the_same_files()
    {
        var folder = Folder(("clips.js", "a();\r\nb();\r\n"), ("render.html", "<p>\n"));

        Assert.Equal("EF07BD6AA739DC4F", AnimationTemplates.VersionOf(folder));
    }

    [Fact]
    public void A_clip_version_covers_the_shared_files_and_its_own_file_only()
    {
        var folder = Folder(("engine.js", "e"), ("runtime.js", "r"), ("animation.css", "c"), ("tor.html", "t"), ("assist.html", "a"));
        var tor = AnimationTemplates.VersionOf(folder, "tor");
        var assist = AnimationTemplates.VersionOf(folder, "assist");
        Assert.NotEqual(tor, assist);

        File.WriteAllText(Path.Combine(folder, "assist.html"), "a2");
        Assert.Equal(tor, AnimationTemplates.VersionOf(folder, "tor"));
        Assert.NotEqual(assist, AnimationTemplates.VersionOf(folder, "assist"));

        File.WriteAllText(Path.Combine(folder, "engine.js"), "e2");
        Assert.NotEqual(tor, AnimationTemplates.VersionOf(folder, "tor"));
    }

    static string Folder(params (string Name, string Text)[] files)
    {
        var folder = Directory.CreateTempSubdirectory("templates").FullName;
        foreach (var (name, text) in files) File.WriteAllText(Path.Combine(folder, name), text);
        return folder;
    }
}
