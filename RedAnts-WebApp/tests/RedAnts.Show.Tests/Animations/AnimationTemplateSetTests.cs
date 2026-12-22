using RedAnts.Domain;
using RedAnts.Show.Domain;
using Xunit;

namespace RedAnts.Show.Tests.Animations;

public class AnimationTemplateSetTests
{
    private static readonly IReadOnlyList<AnimationTemplate> Defaults =
    [
        new("lottie-host.js", "a();\nb();\n"),
        new("tor.html", "<title>Tor</title>\n"),
    ];

    [Fact]
    public void The_version_matches_the_one_the_hall_agent_computes_for_the_same_files()
    {
        var windows = new AnimationTemplate[] { new("clips.js", "a();\r\nb();\r\n"), new("render.html", "<p>\r\n") };
        var linux = new AnimationTemplate[] { new("render.html", "<p>\n"), new("clips.js", "a();\nb();\n") };

        Assert.Equal("EF07BD6AA739DC4F", AnimationTemplateVersion.Of(windows));
        Assert.Equal("EF07BD6AA739DC4F", AnimationTemplateVersion.Of(linux));
    }

    [Fact]
    public void An_override_replaces_the_default_and_changes_the_version()
    {
        var set = AnimationTemplateSet.Empty.With(new AnimationTemplate("lottie-host.js", "c();\n"), Defaults[0]);

        var effective = set.Effective(Defaults);
        Assert.Equal(["lottie-host.js", "tor.html"], effective.Select(t => t.Name));
        Assert.Equal("c();\n", effective[0].Content);
        Assert.NotEqual(AnimationTemplateVersion.Of(Defaults), AnimationTemplateVersion.Of(effective));
    }

    [Fact]
    public void Saving_the_default_content_again_drops_the_override()
    {
        var set = AnimationTemplateSet.Empty.With(new AnimationTemplate("lottie-host.js", "c();\n"), Defaults[0]);

        var back = set.With(new AnimationTemplate("lottie-host.js", "a();\r\nb();\r\n"), Defaults[0]);

        Assert.Empty(back.Changed);
        Assert.Equal(AnimationTemplateVersion.Of(Defaults), AnimationTemplateVersion.Of(back.Effective(Defaults)));
    }

    [Fact]
    public void A_new_animation_without_a_default_is_part_of_the_effective_files_until_it_is_removed()
    {
        var set = AnimationTemplateSet.Empty.With(new AnimationTemplate("timeout.html", "<title>Timeout</title>"), null);

        Assert.Equal(["lottie-host.js", "timeout.html", "tor.html"], set.Effective(Defaults).Select(t => t.Name));
        Assert.Equal(["lottie-host.js", "tor.html"], set.Without("timeout.html").Effective(Defaults).Select(t => t.Name));
    }

    [Theory]
    [InlineData("tor.html", true)]
    [InlineData("strafe-heim.html", true)]
    [InlineData("Tor.html", false)]
    [InlineData("tor.htm", false)]
    [InlineData("../tor.html", false)]
    [InlineData("a b.html", false)]
    [InlineData("-tor.html", false)]
    public void An_animation_file_is_lower_case_letters_digits_and_hyphens(string name, bool clip)
    {
        Assert.Equal(clip, AnimationTemplateNames.IsClip(name));
    }

    [Fact]
    public void Unknown_names_and_empty_or_huge_contents_are_refused()
    {
        Assert.Throws<ValidationException>(() => new AnimationTemplate("evil.exe", "x").Validated());
        Assert.Throws<ValidationException>(() => new AnimationTemplate("clips.js", "x").Validated());
        Assert.Throws<ValidationException>(() => new AnimationTemplate("tor.html", "   ").Validated());
        Assert.Throws<ValidationException>(() => new AnimationTemplate("tor.html", new string('x', AnimationTemplate.MaxBytes + 1)).Validated());
        Assert.Throws<ValidationException>(() => new AnimationTemplateSet([new("tor.html", "a"), new("tor.html", "b")]).Validated());
    }

    [Fact]
    public void Every_shared_file_has_a_description_and_a_content_type()
    {
        Assert.All(AnimationTemplateNames.Shared, name =>
        {
            Assert.NotEmpty(AnimationTemplateNames.Describe(name));
            Assert.StartsWith("text/", AnimationTemplateNames.ContentType(name));
        });
        Assert.Equal("text/html; charset=utf-8", AnimationTemplateNames.ContentType("tor.html"));
    }

    [Fact]
    public void A_clip_file_tells_the_backoffice_its_label_side_and_flags()
    {
        var clip = AnimationClip.Parse(new AnimationTemplate("strafe-gast.html", """
            <!DOCTYPE html>
            <html lang="de">
            <head>
            <meta charset="utf-8">
            <TITLE> Strafe Gast </TITLE>
            <meta name="description" content="Tafel &amp; Powerplay">
            <meta name="side" content="away">
            <meta name="penalty" content="yes">
            </head>
            """));

        Assert.Equal(("strafe-gast", "Strafe Gast", "Tafel & Powerplay"), (clip.Id, clip.Label, clip.Description));
        Assert.False(clip.Home);
        Assert.True(clip.Penalty);
        Assert.Equal("strafe-gast.html", clip.File);
    }

    [Fact]
    public void A_clip_file_without_metadata_is_a_home_clip_named_after_its_file()
    {
        var clip = AnimationClip.Parse(new AnimationTemplate("jubel.html", "<script>animation({})</script>"));

        Assert.Equal(("jubel", "jubel", ""), (clip.Id, clip.Label, clip.Description));
        Assert.True(clip.Home);
        Assert.False(clip.Penalty);
    }

    [Theory]
    [InlineData("<animation side=\"home\"><photo anim=\"rise\" at=\"0\"></photo></animation>")]
    [InlineData("<animation side=\"home\"><name></name></animation>")]
    [InlineData("<animation side=\"away\"><number></number></animation>")]
    public void A_clip_that_places_a_player_element_needs_a_player(string markup)
    {
        Assert.False(AnimationClip.Parse(new AnimationTemplate("tor.html", markup)).Team);
    }

    [Theory]
    [InlineData("<animation side=\"home\"><reveal as=\"ownGoal\"></reveal></animation>")]
    [InlineData("<animation side=\"home\"><banner>Make some noise!</banner><confetti at=\"0\"></confetti></animation>")]
    public void A_clip_without_a_player_element_speaks_for_the_club(string markup)
    {
        Assert.True(AnimationClip.Parse(new AnimationTemplate("noise.html", markup)).Team);
    }

    [Fact]
    public void A_self_contained_page_shows_no_player_and_stands_on_its_own()
    {
        var advert = AnimationClip.Parse(new AnimationTemplate("gastro.html",
            "<title>Gastro</title><body><h1>Bratwurst</h1><script>window.clip={ready:true,duration:8000}</script></body>"));

        Assert.True(advert.Team);
        Assert.Equal("Gastro", advert.Label);
    }

    [Fact]
    public void The_clips_of_a_template_set_are_sorted_by_label_and_found_by_id()
    {
        var templates = new AnimationTemplate[]
        {
            new("lottie-host.js", "x"),
            new("tor.html", "<title>Tor</title>"),
            new("assist.html", "<title>Assist</title>"),
            new("eigentor.html", "<title>Eigentor</title><animation side=\"home\"><reveal as=\"ownGoal\"></reveal></animation>"),
        };

        Assert.Equal(["Assist", "Eigentor", "Tor"], AnimationClips.From(templates).Select(c => c.Label));
        Assert.True(AnimationClips.Find(templates, "EIGENTOR")!.Team);
        Assert.Null(AnimationClips.Find(templates, "lottie-host"));
    }

    [Fact]
    public void A_penalty_clip_falls_back_to_two_minutes()
    {
        var penalty = new AnimationClip("strafe-heim", "Strafe Heim", "", true, true, false);
        var goal = new AnimationClip("tor", "Tor", "", true, false, false);

        Assert.Equal("10", AnimationClips.PenaltyOf(penalty, "10"));
        Assert.Equal("2", AnimationClips.PenaltyOf(penalty, "99"));
        Assert.Equal("", AnimationClips.PenaltyOf(goal, "10"));
    }
}
