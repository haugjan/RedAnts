using RedAnts.Domain;
using RedAnts.Show.Domain;
using Xunit;

namespace RedAnts.Show.Tests.Animations;

public class AnimationTemplateSetTests
{
    private static readonly IReadOnlyList<AnimationTemplate> Defaults =
    [
        new("render.html", "<p>\n"),
        new("clips.js", "a();\nb();\n"),
    ];

    [Fact]
    public void The_version_matches_the_one_the_hall_agent_computes_for_the_same_files()
    {
        var windows = new AnimationTemplate[] { new("clips.js", "a();\r\nb();\r\n"), new("render.html", "<p>\r\n") };

        Assert.Equal("EF07BD6AA739DC4F", AnimationTemplateVersion.Of(windows));
        Assert.Equal("EF07BD6AA739DC4F", AnimationTemplateVersion.Of(Defaults));
    }

    [Fact]
    public void An_override_replaces_the_default_and_changes_the_version()
    {
        var set = AnimationTemplateSet.Empty.With(new AnimationTemplate("clips.js", "c();\n"), Defaults[1]);

        var effective = set.Effective(Defaults);
        Assert.Equal(["clips.js", "render.html"], effective.Select(t => t.Name));
        Assert.Equal("c();\n", effective[0].Content);
        Assert.NotEqual(AnimationTemplateVersion.Of(Defaults), AnimationTemplateVersion.Of(effective));
    }

    [Fact]
    public void Saving_the_default_content_again_drops_the_override()
    {
        var set = AnimationTemplateSet.Empty.With(new AnimationTemplate("clips.js", "c();\n"), Defaults[1]);

        var back = set.With(new AnimationTemplate("clips.js", "a();\r\nb();\r\n"), Defaults[1]);

        Assert.Empty(back.Changed);
        Assert.Equal(AnimationTemplateVersion.Of(Defaults), AnimationTemplateVersion.Of(back.Effective(Defaults)));
    }

    [Fact]
    public void Without_removes_only_the_named_override()
    {
        var set = AnimationTemplateSet.Empty
            .With(new AnimationTemplate("clips.js", "c();\n"), null)
            .With(new AnimationTemplate("render.html", "<b>\n"), null);

        Assert.Equal(["render.html"], set.Without("clips.js").Changed.Select(t => t.Name));
    }

    [Fact]
    public void Unknown_names_and_empty_or_huge_contents_are_refused()
    {
        Assert.Throws<ValidationException>(() => new AnimationTemplate("evil.exe", "x").Validated());
        Assert.Throws<ValidationException>(() => new AnimationTemplate("clips.js", "   ").Validated());
        Assert.Throws<ValidationException>(() => new AnimationTemplate("clips.js", new string('x', AnimationTemplate.MaxBytes + 1)).Validated());
        Assert.Throws<ValidationException>(() => new AnimationTemplateSet([new("clips.js", "a"), new("clips.js", "b")]).Validated());
    }

    [Fact]
    public void Every_known_template_has_a_description_and_a_content_type()
    {
        Assert.All(AnimationTemplateNames.All, name =>
        {
            Assert.NotEmpty(AnimationTemplateNames.Describe(name));
            Assert.StartsWith("text/", AnimationTemplateNames.ContentType(name));
        });
    }

    [Fact]
    public void A_penalty_clip_falls_back_to_two_minutes()
    {
        var penalty = AnimationClips.Find("strafe-heim")!;
        var goal = AnimationClips.Find("tor")!;

        Assert.Equal("10", AnimationClips.PenaltyOf(penalty, "10"));
        Assert.Equal("2", AnimationClips.PenaltyOf(penalty, "99"));
        Assert.Equal("", AnimationClips.PenaltyOf(goal, "10"));
    }
}
