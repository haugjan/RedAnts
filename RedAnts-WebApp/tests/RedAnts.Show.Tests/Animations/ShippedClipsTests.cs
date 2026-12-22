using RedAnts.Show.Domain;
using RedAnts.Show.Features.Animations.Infrastructure;
using Xunit;

namespace RedAnts.Show.Tests.Animations;

// Guards the clips that actually ship. Whether a clip needs a player is read out of its markup,
// so an edit that drops a player element silently changes what the backoffice offers; these
// tests make that change fail here instead of on a matchday.
public class ShippedClipsTests
{
    static readonly IReadOnlyList<AnimationTemplate> Shipped = new EmbeddedAnimationTemplates().All();

    static AnimationClip Clip(string id) =>
        AnimationClips.Find(Shipped, id) ?? throw new InvalidOperationException($"Der Clip {id} fehlt im Paket");

    // «tor» faellt in dem Moment, in dem das Tor faellt: da steht noch nicht fest, wer
    // getroffen hat. Die Spielerin kommt danach mit «tor-heim». Powerplay und Boxplay
    // sagen, was aus einer Strafe folgt, und zeigen darum auch niemanden.
    [Theory]
    [InlineData("tor")]
    [InlineData("powerplay")]
    [InlineData("boxplay")]
    [InlineData("eigentor")]
    [InlineData("noise")]
    public void A_clip_that_belongs_to_nobody_speaks_for_the_club(string id)
    {
        Assert.True(Clip(id).Team);
    }

    [Theory]
    [InlineData("tor-heim")]
    [InlineData("assist")]
    [InlineData("assist-gast")]
    [InlineData("bigsave")]
    [InlineData("bp-heim")]
    [InlineData("strafe-heim")]
    [InlineData("six-heim")]
    [InlineData("kader-heim")]
    [InlineData("gegentor")]
    [InlineData("bp-gast")]
    [InlineData("strafe-gast")]
    [InlineData("six-gast")]
    [InlineData("kader-gast")]
    public void A_clip_about_a_person_needs_a_player(string id)
    {
        Assert.False(Clip(id).Team);
    }

    [Theory]
    [InlineData("gegentor", false)]
    [InlineData("assist-gast", false)]
    [InlineData("strafe-gast", false)]
    [InlineData("tor-heim", true)]
    [InlineData("strafe-heim", true)]
    public void Every_clip_knows_which_side_it_belongs_to(string id, bool home)
    {
        Assert.Equal(home, Clip(id).Home);
    }

    [Fact]
    public void Every_shipped_clip_carries_a_title()
    {
        var nameless = AnimationClips.From(Shipped).Where(clip => clip.Label == clip.Id).Select(clip => clip.Id).ToList();

        Assert.Empty(nameless);
    }
}
