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

        Assert.Equal(ClipCatalog.TemplateVersionOf(windows), ClipCatalog.TemplateVersionOf(linux));
    }

    [Fact]
    public void A_changed_template_changes_the_template_version()
    {
        var before = Folder(("clips.js", "a();\n"));
        var after = Folder(("clips.js", "b();\n"));

        Assert.NotEqual(ClipCatalog.TemplateVersionOf(before), ClipCatalog.TemplateVersionOf(after));
    }

    static string Folder(params (string Name, string Text)[] files)
    {
        var folder = Directory.CreateTempSubdirectory("templates").FullName;
        foreach (var (name, text) in files) File.WriteAllText(Path.Combine(folder, name), text);
        return folder;
    }
}
