using RedAnts.Show.Domain;
using RedAnts.Show.Features.Animations;
using Xunit;

namespace RedAnts.Show.Tests.Animations;

// Eine Vorlage beschreibt beide Flächen. Die Vorschau muss deshalb sagen können, welche sie
// zeigt, und in der Form, die die Halle wirklich bekommt.
public class AnimationSurfaceTests
{
    static readonly AnimationClip Flach = new("tor-heim", "Tor Heim", "", true, false, false);

    static readonly AnimationClip Voll = new("tor", "Tor", "", true, false, true, Height: AnimationClip.FullHeight);

    [Fact]
    public void The_wall_needs_no_surface_in_the_url()
    {
        var url = AnimationPreviewController.PreviewUrl(Flach, "", "v1", surface: AnimationSurfaces.Wall);

        Assert.DoesNotContain("flaeche=", url);
        Assert.Contains("tor-heim.html", url);
    }

    [Theory]
    [InlineData(AnimationSurfaces.Band)]
    [InlineData(AnimationSurfaces.Hall)]
    public void Every_other_surface_says_so(string surface)
    {
        Assert.Contains($"flaeche={surface}", AnimationPreviewController.PreviewUrl(Flach, "", "v1", surface: surface));
    }

    [Fact]
    public void The_wall_keeps_the_height_the_page_declares()
    {
        Assert.Equal((1024, AnimationClip.WallHeight), AnimationSurfaces.Size(AnimationSurfaces.Wall, Flach.Height));
        Assert.Equal((1024, AnimationClip.FullHeight), AnimationSurfaces.Size(AnimationSurfaces.Wall, Voll.Height));
    }

    [Fact]
    public void The_band_is_the_same_whatever_the_wall_does()
    {
        Assert.Equal((2304, 768), AnimationSurfaces.Size(AnimationSurfaces.Band, Flach.Height));
        Assert.Equal((2304, 768), AnimationSurfaces.Size(AnimationSurfaces.Band, Voll.Height));
    }

    // Das Hallenbild traegt die Wand oben und die vier Streifen darunter, also waechst es
    // mit der Wand mit.
    [Fact]
    public void The_hall_picture_carries_the_wall_and_the_band()
    {
        Assert.Equal((2304, AnimationClip.WallHeight + 768), AnimationSurfaces.Size(AnimationSurfaces.Hall, Flach.Height));
        Assert.Equal((2304, AnimationClip.FullHeight + 768), AnimationSurfaces.Size(AnimationSurfaces.Hall, Voll.Height));
    }
}
